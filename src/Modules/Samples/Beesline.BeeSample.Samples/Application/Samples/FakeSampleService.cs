using Beesline.BeeSample.Samples.Application.Requests;
using Beesline.BeeSample.Samples.Domain;
using Beesline.BeeSample.SharedKernel.Auditing;
using Beesline.BeeSample.SharedKernel.Paging;
using Beesline.BeeSample.SharedKernel.Results;
using Beesline.BeeSample.SharedKernel.Security;
using Beesline.BeeSample.SharedKernel.Time;
using Microsoft.Extensions.Logging;

namespace Beesline.BeeSample.Samples.Application.Samples;

/// <summary>
/// Stage A (FEATURE_STANDARD §7): invented samples held in memory, so the Sample Library can be clicked through
/// before the database exists. Search, filters, sorting, paging and the sample rules the screens show (fragrance
/// orientation, discard and restore, delete only without history, concurrency) behave as the real service will.
/// All names, suppliers and people are invented. Changes last until the app restarts.
/// </summary>
internal sealed class FakeSampleService(
    FakeSampleService.Store store,
    ICurrentUser currentUser,
    IClock clock,
    ILogger<FakeSampleService> logger) : ISampleService
{
    public const int MaxReasonLength = 500;

    public Task<PagedResult<SampleListItemDto>> ListAsync(SampleListQuery query, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(query);

        IEnumerable<SampleDetailsDto> rows = store.Snapshot();
        rows = query.Status == SampleStatusFilter.Discarded
            ? rows.Where(s => s.Status == SampleStatus.Discarded)
            : rows.Where(s => s.Status == SampleStatus.Active);
        if (query.ZeroStockOnly == true)
        {
            rows = rows.Where(s => s.RemainingGrams == 0);
        }

        if (query.SearchTerm is { } term)
        {
            rows = rows.Where(s => Matches(s, term));
        }

        var sorted = Sort(rows, query).ToList();
        var page = sorted.Skip(query.Skip).Take(query.SafePageSize).Select(s => ToListItem(s, DateOnly.FromDateTime(clock.UtcNow))).ToList();
        return Task.FromResult(new PagedResult<SampleListItemDto>(page, sorted.Count, query.SafePage, query.SafePageSize));
    }

    public Task<Result<SampleDetailsDto>> GetAsync(int id, CancellationToken ct) =>
        Task.FromResult(store.Find(id) is { } sample
            ? Result<SampleDetailsDto>.Success(sample)
            : Result<SampleDetailsDto>.Failure(NotFound()));

    public Task<SampleLookupsDto> GetLookupsAsync(CancellationToken ct) => Task.FromResult(new SampleLookupsDto(
        SeedData.Suppliers, SeedData.Functions, SeedData.PhysicalForms, SeedData.Projects,
        [.. SeedData.Ingredients.Select(i => new LookupItemDto(i.IngredientId, $"{i.InciName} · {i.Code}"))]));

    public Task<Result<int>> CreateAsync(CreateSampleCommand command, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(command);

        var result = store.Write(all =>
        {
            if (CheckFields(command) is { } error)
            {
                return Result<int>.Failure(error);
            }

            var id = all.Count == 0 ? 1 : all.Max(s => s.Id) + 1;
            var number = all.Count == 0 ? 1 : all.Max(s => CodeNumber(s.Code)) + 1;
            var sample = Build(command, id, $"SL-{number:0000}", new AuditInfo(UserName, clock.UtcNow, null, null), store.NextVersion()) with
            {
                Status = SampleStatus.Active,
            };
            all.Add(sample);
            return Result<int>.Success(id);
        });

        if (result.IsSuccess)
        {
            logger.LogInformation("Sample {SampleId} created by {UserId}", result.Value, currentUser.UserId);
        }

        return Task.FromResult(result);
    }

    public Task<Result> UpdateAsync(UpdateSampleCommand command, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(command);

        var result = store.Write(all =>
        {
            var index = all.FindIndex(s => s.Id == command.Id);
            if (index < 0)
            {
                return Result.Failure(NotFound());
            }

            var current = all[index];
            if (current.Status == SampleStatus.Discarded)
            {
                return Result.Failure(IsDiscarded(current));
            }

            if (!current.RowVersion.AsSpan().SequenceEqual(command.RowVersion))
            {
                return Result.Failure(Error.Conflict(
                    "Samples.Changed",
                    "Someone else saved this sample after you opened it. Reload the page to see their changes, then make yours again."));
            }

            if (CheckFields(command) is { } error)
            {
                return Result.Failure(error);
            }

            var audit = current.Audit with { ModifiedBy = UserName, ModifiedAtUtc = clock.UtcNow };
            all[index] = Build(command, current.Id, current.Code, audit, store.NextVersion()) with
            {
                Status = current.Status,
                ShelfLocation = current.ShelfLocation,
                Pieces = current.Pieces,
                Transactions = current.Transactions,
                Locations = current.Locations,
            };
            return Result.Success();
        });

        if (result.IsSuccess)
        {
            logger.LogInformation("Sample {SampleId} updated by {UserId}", command.Id, currentUser.UserId);
        }

        return Task.FromResult(result);
    }

    public Task<Result> ReceiveAsync(ReceiveDeliveryCommand command, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(command);

        var result = store.Write(all =>
        {
            var index = all.FindIndex(s => s.Id == command.SampleId);
            if (index < 0)
            {
                return Result.Failure(NotFound());
            }

            var current = all[index];
            if (current.Status == SampleStatus.Discarded)
            {
                return Result.Failure(IsDiscarded(current));
            }

            if (!current.RowVersion.AsSpan().SequenceEqual(command.RowVersion))
            {
                return Result.Failure(Error.Conflict(
                    "Samples.Changed",
                    "Someone else changed this sample after you opened the form. Reload the page to see their change, then receive again."));
            }

            if (CheckDelivery(command) is { } error)
            {
                return Result.Failure(error);
            }

            var place = current.ShelfLocation;
            if (place is null)
            {
                var shelved = Shelve(command.ShelfLocation, all);
                if (shelved.IsFailure)
                {
                    return Result.Failure(shelved.Errors);
                }

                place = shelved.Value;
            }

            all[index] = WithDelivery(current, command, place, all);
            return Result.Success();
        });

        if (result.IsSuccess)
        {
            logger.LogInformation(
                "Delivery of {Grams} g in {Pieces} pieces received for sample {SampleId} by {UserId}",
                command.QuantityGrams, command.PieceCount, command.SampleId, currentUser.UserId);
        }

        return Task.FromResult(result);
    }

    public Task<ShelfChoicesDto> GetShelfChoicesAsync(int sampleId, CancellationToken ct)
    {
        var all = store.Snapshot();
        var occupied = Occupied(all).ToList();
        var plan = FakeShelfPlan.Plan;
        IReadOnlyList<ShelfCellDto> cells = [.. ShelfAddress.CellsWithRoom(occupied)
            .Select(r => new ShelfCellDto(r.Cell.ToString(), r.Used, ShelfCellRoom.Capacity, r.Next.ToString(), plan.ZoneOf(r.Cell)?.Name))];

        var sample = all.FirstOrDefault(s => s.Id == sampleId);
        var zone = sample is null ? null : plan.ZoneFor(sample.Source, sample.Category, sample.Orientation);
        var suggested = zone is null ? null : ShelfPlan.Suggest(zone, occupied);
        var current = ShelfAddress.TryParse(sample?.ShelfLocation, out var here) ? here.Cell.ToString() : null;
        return Task.FromResult(new ShelfChoicesDto(cells, suggested?.ToString(), zone?.Name, zone?.Range, current));
    }

    public Task<IReadOnlyList<string>> GetFormulatorsAsync(CancellationToken ct) =>
        Task.FromResult(SeedData.Formulators);

    public Task<Result> CheckOutAsync(CheckOutPieceCommand command, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(command);
        var formulator = SeedData.Formulators.FirstOrDefault(f => string.Equals(f, command.Formulator?.Trim(), StringComparison.OrdinalIgnoreCase));
        var reason = command.ExpiredReason?.Trim();
        var result = ChangePiece(command.SampleId, command.RowVersion, command.PieceNumber, (sample, piece) =>
        {
            if (piece.State != PieceState.InStock)
            {
                return Result<SampleDetailsDto>.Failure(NotInStock(piece));
            }

            if (formulator is null)
            {
                return Result<SampleDetailsDto>.Failure(Error.Validation(
                    "Samples.UnknownFormulator", "Choose a formulator from the list.", nameof(command.Formulator)));
            }

            if (CheckDate(command.CheckedOutOn, piece.ReceivedOn, "checkout", "it was received", nameof(command.CheckedOutOn)) is { } dateError)
            {
                return Result<SampleDetailsDto>.Failure(dateError);
            }

            var expired = piece.ExpiresOn < command.CheckedOutOn;
            if (expired && string.IsNullOrEmpty(reason))
            {
                return Result<SampleDetailsDto>.Failure(Error.Validation(
                    "Samples.PieceExpired",
                    $"Piece #{piece.Number} expired on {piece.ExpiresOn:dd-MMM-yyyy}. Give a reason to issue it anyway, or choose another piece.",
                    nameof(command.ExpiredReason)));
            }

            if (reason?.Length > MaxReasonLength)
            {
                return Result<SampleDetailsDto>.Failure(Error.Validation(
                    "Samples.ReasonTooLong", $"Shorten the reason to {MaxReasonLength} characters or fewer.", nameof(command.ExpiredReason)));
            }

            var note = expired ? $". Expired on {piece.ExpiresOn:dd-MMM-yyyy}, issued because: {reason}" : string.Empty;
            return Result<SampleDetailsDto>.Success(WithPieces(
                sample,
                [piece with { State = PieceState.CheckedOut, HeldBy = formulator, HeldSince = command.CheckedOutOn }],
                new SampleTransactionDto(command.CheckedOutOn, "Checked out", piece.RemainingGrams, $"Piece #{piece.Number} to {formulator}{note}", UserName)));
        }, refuseRequested: true);

        Log(result, "Piece {Piece} of sample {SampleId} checked out by {UserId}", command.PieceNumber, command.SampleId);
        return Task.FromResult(result);
    }

    public Task<Result> ReturnAsync(ReturnPieceCommand command, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(command);
        var result = ChangePiece(command.SampleId, command.RowVersion, command.PieceNumber, (sample, piece) =>
        {
            if (piece.State != PieceState.CheckedOut)
            {
                return Result<SampleDetailsDto>.Failure(Error.Conflict(
                    "Samples.PieceNotOut", $"Piece #{piece.Number} isn't checked out, so there is nothing to return. Reload the page to see its state."));
            }

            if (CheckDate(command.ReturnedOn, piece.HeldSince ?? piece.ReceivedOn, "return", "it was checked out", nameof(command.ReturnedOn)) is { } dateError)
            {
                return Result<SampleDetailsDto>.Failure(dateError);
            }

            var used = command.UsedGrams;
            if (used < 0 || decimal.Round(used, 2) != used || used > piece.RemainingGrams)
            {
                return Result<SampleDetailsDto>.Failure(Error.Validation(
                    "Samples.UsedGrams",
                    $"Enter the grams used, from 0 up to the {piece.RemainingGrams:N2} g piece #{piece.Number} had left, with at most 2 decimals.",
                    nameof(command.UsedGrams)));
            }

            var left = piece.RemainingGrams - used;
            var state = left == 0 ? PieceState.Depleted : PieceState.InStock;
            var outcome = left == 0 ? "nothing left, piece depleted" : $"{left:N2} g left";
            return Result<SampleDetailsDto>.Success(WithPieces(
                sample,
                [piece with { RemainingGrams = left, State = state, HeldBy = null, HeldSince = null }],
                new SampleTransactionDto(
                    command.ReturnedOn, "Returned", used, $"Piece #{piece.Number} returned by {piece.HeldBy}, {used:N2} g used, {outcome}", UserName)));
        }, (requests, piece) =>
        {
            // Request rule 8: returning a requested piece closes the request with the grams used.
            var given = requests.FindIndex(r => r.SampleId == command.SampleId && r.PieceNumber == piece.Number && r.Status == PieceRequestStatus.Given);
            if (given >= 0)
            {
                requests[given] = requests[given] with { Status = PieceRequestStatus.Returned, UsedGrams = command.UsedGrams };
            }
        });

        Log(result, "Piece {Piece} of sample {SampleId} returned by {UserId}", command.PieceNumber, command.SampleId);
        return Task.FromResult(result);
    }

    public Task<Result> DiscardPiecesAsync(DiscardPiecesCommand command, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(command);
        var reason = command.Reason?.Trim() ?? string.Empty;
        var numbers = command.PieceNumbers.Distinct().Order().ToList();
        var result = store.Write((all, requests) =>
        {
            var index = all.FindIndex(s => s.Id == command.SampleId);
            if (index < 0)
            {
                return Result.Failure(NotFound());
            }

            var current = all[index];
            if (Unchangeable(current, command.RowVersion) is { } stale)
            {
                return Result.Failure(stale);
            }

            if (numbers.Count == 0)
            {
                return Result.Failure(Error.Validation("Samples.NoPieces", "Choose at least one piece to discard.", nameof(command.PieceNumbers)));
            }

            if (reason.Length is 0 or > MaxReasonLength)
            {
                return Result.Failure(Error.Validation(
                    "Samples.DiscardReason", $"Give a reason for discarding, up to {MaxReasonLength} characters.", nameof(command.Reason)));
            }

            List<SamplePieceDto> pieces = [];
            foreach (var number in numbers)
            {
                var piece = current.Pieces.FirstOrDefault(p => p.Number == number);
                if (piece is null)
                {
                    return Result.Failure(NoSuchPiece(current, number));
                }

                if (piece.State != PieceState.InStock)
                {
                    return Result.Failure(NotInStock(piece));
                }

                if (Requested(requests, current.Id, number) is { } pending)
                {
                    return Result.Failure(pending);
                }

                pieces.Add(piece with { State = PieceState.Discarded });
            }

            var today = DateOnly.FromDateTime(clock.UtcNow);
            var list = string.Join(", ", numbers.Select(n => $"#{n}"));
            all[index] = WithPieces(
                current,
                pieces,
                new SampleTransactionDto(
                    today, "Discarded", pieces.Sum(p => p.RemainingGrams), $"{(pieces.Count == 1 ? "Piece" : "Pieces")} {list} discarded: {reason}", UserName));
            return Result.Success();
        });

        Log(result, "Pieces {Pieces} of sample {SampleId} discarded by {UserId}", string.Join(",", numbers), command.SampleId);
        return Task.FromResult(result);
    }

    public Task<Result> MoveAsync(MoveSampleCommand command, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(command);
        var reason = command.Reason?.Trim() ?? string.Empty;
        string? moved = null;
        var result = store.Write(all =>
        {
            var index = all.FindIndex(s => s.Id == command.SampleId);
            if (index < 0)
            {
                return Result.Failure(NotFound());
            }

            var current = all[index];
            if (Unchangeable(current, command.RowVersion) is { } error)
            {
                return Result.Failure(error);
            }

            if (!ShelfAddress.TryParse(current.ShelfLocation, out var here))
            {
                return Result.Failure(Error.Conflict(
                    "Samples.NotShelved",
                    $"{current.Code} isn't on the rack yet. It gets its place when its first delivery is received."));
            }

            var errors = new List<Error>();
            if (reason.Length is 0 or > MaxReasonLength)
            {
                errors.Add(Error.Validation(
                    "Samples.MoveReason", $"Give a reason for the move, up to {MaxReasonLength} characters.", "Reason"));
            }

            Result<string>? shelved = null;
            if (ShelfAddress.TryParse(command.ShelfLocation, out var wanted) && wanted.Cell == here.Cell)
            {
                errors.Add(Error.Validation(
                    "Samples.SameCell", $"{current.Code} is already in {here.Cell}. Choose another cell.", "ShelfLocation"));
            }
            else
            {
                shelved = Shelve(command.ShelfLocation, all);
                errors.AddRange(shelved.Errors);
            }

            if (errors.Count > 0)
            {
                return Result.Failure(errors);
            }

            var place = shelved!.Value;
            var today = DateOnly.FromDateTime(clock.UtcNow);
            all[index] = current with
            {
                ShelfLocation = place,
                Locations = [new SampleLocationDto(today, place, UserName, reason), .. current.Locations],
                Transactions = [new SampleTransactionDto(today, "Moved", null, $"Moved from {here} to {place}: {reason}", UserName), .. current.Transactions],
                Audit = current.Audit with { ModifiedBy = UserName, ModifiedAtUtc = clock.UtcNow },
                RowVersion = store.NextVersion(),
            };
            moved = place;
            return Result.Success();
        });

        if (result.IsSuccess)
        {
            logger.LogInformation("Sample {SampleId} moved to {Location} by {UserId}", command.SampleId, moved, currentUser.UserId);
        }

        return Task.FromResult(result);
    }

    public Task<Result> DiscardAsync(int id, string reason, CancellationToken ct)
    {
        var trimmed = reason?.Trim() ?? string.Empty;
        var result = store.Write(all =>
        {
            var index = all.FindIndex(s => s.Id == id);
            if (index < 0)
            {
                return Result.Failure(NotFound());
            }

            var current = all[index];
            if (trimmed.Length is 0 or > MaxReasonLength)
            {
                return Result.Failure(Error.Validation(
                    "Samples.DiscardReason", $"Give a reason for discarding, up to {MaxReasonLength} characters."));
            }

            if (current.Status == SampleStatus.Discarded)
            {
                return Result.Failure(Error.Conflict("Samples.AlreadyDiscarded", $"{current.Code} is already discarded."));
            }

            var holders = current.Pieces.Where(p => p.State == PieceState.CheckedOut).Select(p => $"piece #{p.Number} with {p.HeldBy}").ToList();
            if (holders.Count > 0)
            {
                return Result.Failure(Error.Conflict(
                    "Samples.PiecesOut",
                    $"{current.Code} still has {string.Join(", ", holders)}. Take the pieces back first, then discard the sample."));
            }

            all[index] = current with
            {
                Status = SampleStatus.Discarded,
                Discard = new SampleDiscardDto(trimmed, UserName, clock.UtcNow),
                Audit = current.Audit with { ModifiedBy = UserName, ModifiedAtUtc = clock.UtcNow },
                RowVersion = store.NextVersion(),
            };
            return Result.Success();
        });

        if (result.IsSuccess)
        {
            logger.LogInformation("Sample {SampleId} discarded by {UserId}", id, currentUser.UserId);
        }

        return Task.FromResult(result);
    }

    public Task<Result> RestoreAsync(int id, CancellationToken ct)
    {
        var result = store.Write(all =>
        {
            var index = all.FindIndex(s => s.Id == id);
            if (index < 0)
            {
                return Result.Failure(NotFound());
            }

            var current = all[index];
            if (current.Status != SampleStatus.Discarded)
            {
                return Result.Failure(Error.Conflict("Samples.NotDiscarded", $"{current.Code} is not discarded."));
            }

            all[index] = current with
            {
                Status = SampleStatus.Active,
                Discard = null,
                Audit = current.Audit with { ModifiedBy = UserName, ModifiedAtUtc = clock.UtcNow },
                RowVersion = store.NextVersion(),
            };
            return Result.Success();
        });

        if (result.IsSuccess)
        {
            logger.LogInformation("Sample {SampleId} restored by {UserId}", id, currentUser.UserId);
        }

        return Task.FromResult(result);
    }

    public Task<Result> DeleteAsync(int id, CancellationToken ct)
    {
        var result = store.Write(all =>
        {
            var current = all.Find(s => s.Id == id);
            if (current is null)
            {
                return Result.Failure(NotFound());
            }

            if (current.HasHistory)
            {
                return Result.Failure(Error.Conflict(
                    "Samples.HasHistory",
                    $"{current.Code} has {current.Transactions.Count} transactions, so it can't be deleted permanently. Discard it instead."));
            }

            all.Remove(current);
            return Result.Success();
        });

        if (result.IsSuccess)
        {
            logger.LogInformation("Sample {SampleId} deleted by {UserId}", id, currentUser.UserId);
        }

        return Task.FromResult(result);
    }

    private string UserName => currentUser.DisplayName ?? "Unknown user";

    /// <summary>
    /// The checks every piece action shares: the sample exists, isn't discarded and hasn't changed since the form
    /// opened (receiving rule 8), and the piece exists. The change and its history entry are saved together.
    /// </summary>
    private Result ChangePiece(
        int sampleId,
        byte[] rowVersion,
        int pieceNumber,
        Func<SampleDetailsDto, SamplePieceDto, Result<SampleDetailsDto>> change,
        Action<List<StoredRequest>, SamplePieceDto>? alsoRequests = null,
        bool refuseRequested = false) =>
        store.Write((all, requests) =>
        {
            var index = all.FindIndex(s => s.Id == sampleId);
            if (index < 0)
            {
                return Result.Failure(NotFound());
            }

            var current = all[index];
            if (Unchangeable(current, rowVersion) is { } error)
            {
                return Result.Failure(error);
            }

            var piece = current.Pieces.FirstOrDefault(p => p.Number == pieceNumber);
            if (piece is null)
            {
                return Result.Failure(NoSuchPiece(current, pieceNumber));
            }

            if (refuseRequested && Requested(requests, current.Id, pieceNumber) is { } pending)
            {
                return Result.Failure(pending);
            }

            var changed = change(current, piece);
            if (changed.IsFailure)
            {
                return Result.Failure(changed.Errors);
            }

            all[index] = changed.Value;
            alsoRequests?.Invoke(requests, piece);
            return Result.Success();
        });

    /// <summary>Request rule 2: a piece someone has asked for goes to them, through Give, or is rejected first.</summary>
    internal static Error? Requested(List<StoredRequest> requests, int sampleId, int pieceNumber) =>
        requests.FirstOrDefault(r => r.SampleId == sampleId && r.PieceNumber == pieceNumber && r.Status == PieceRequestStatus.Pending) is { } r
            ? Error.Conflict(
                "Samples.PieceRequested",
                $"Piece #{pieceNumber} is requested by {r.RequestedBy}. Give or reject the request on Requests & Checkouts first.")
            : null;

    private static Error? Unchangeable(SampleDetailsDto sample, byte[] rowVersion) =>
        sample.Status == SampleStatus.Discarded ? IsDiscarded(sample)
        : !sample.RowVersion.AsSpan().SequenceEqual(rowVersion) ? Error.Conflict(
            "Samples.Changed",
            "Someone else changed this sample after you opened the form. Reload the page to see their change, then try again.")
        : null;

    private static Error NoSuchPiece(SampleDetailsDto sample, int number) => Error.NotFound(
        "Samples.NoSuchPiece", $"{sample.Code} has no piece #{number}. Go back to the sample and choose a piece from its stock.");

    internal static Error NotInStock(SamplePieceDto piece) => Error.Conflict(
        "Samples.PieceNotInStock",
        piece.State switch
        {
            PieceState.CheckedOut => $"Piece #{piece.Number} is checked out to {piece.HeldBy}. Log its return first.",
            PieceState.Depleted => $"Piece #{piece.Number} is depleted: nothing is left of it.",
            _ => $"Piece #{piece.Number} is already discarded.",
        });

    /// <summary>Checkout rule 5: backdated is fine, the future isn't, and not before the piece's previous step.</summary>
    private Error? CheckDate(DateOnly date, DateOnly earliest, string what, string after, string field)
    {
        var today = DateOnly.FromDateTime(clock.UtcNow);
        return date > today
            ? Error.Validation("Samples.FutureDate", $"The {what} date can't be in the future. Enter {today:dd-MMM-yyyy} or earlier.", field)
            : date < earliest
                ? Error.Validation("Samples.DateTooEarly", $"The {what} date can't be before {after} ({earliest:dd-MMM-yyyy}).", field)
                : null;
    }

    /// <summary>The sample with the changed pieces and a new history entry, newest first.</summary>
    private SampleDetailsDto WithPieces(SampleDetailsDto sample, IReadOnlyList<SamplePieceDto> changed, SampleTransactionDto entry) =>
        WithPieces(sample, changed, entry, UserName, clock.UtcNow, store.NextVersion());

    internal static SampleDetailsDto WithPieces(
        SampleDetailsDto sample, IReadOnlyList<SamplePieceDto> changed, SampleTransactionDto entry, string user, DateTime nowUtc, byte[] rowVersion) => sample with
        {
            Pieces = [.. sample.Pieces.Select(p => changed.FirstOrDefault(c => c.Number == p.Number) ?? p)],
            Transactions = [entry, .. sample.Transactions],
            Audit = sample.Audit with { ModifiedBy = user, ModifiedAtUtc = nowUtc },
            RowVersion = rowVersion,
        };

    private void Log(Result result, string message, object piece, int sampleId)
    {
        if (result.IsSuccess)
        {
#pragma warning disable CA2254 // The templates are constants passed in by the callers above.
            logger.LogInformation(message, piece, sampleId, currentUser.UserId);
#pragma warning restore CA2254
        }
    }

    internal static Error NotFound() => Error.NotFound(
        "Samples.NotFound",
        "This sample doesn't exist. Go back to the Sample Library and search for it.");

    internal static Error IsDiscarded(SampleDetailsDto sample) => Error.Conflict(
        "Samples.Discarded",
        $"{sample.Code} is discarded, so it can't be changed. Restore it to the library first.");

    /// <summary>Receiving rules 1, 2 and 7, and the dates.</summary>
    private static Error? CheckDelivery(ReceiveDeliveryCommand d)
    {
        if (string.IsNullOrWhiteSpace(d.Batch))
        {
            return Error.Validation("Samples.BatchRequired", "Enter the batch or lot.", nameof(d.Batch));
        }

        if (d.ExpiresOn <= d.ReceivedOn)
        {
            return Error.Validation("Samples.ExpiryBeforeReception", "Expiry must be after the reception date.", nameof(d.ExpiresOn));
        }

        if (!DeliverySplit.IsValidQuantity(d.QuantityGrams))
        {
            return Error.Validation(
                "Samples.Quantity", "Enter a quantity above 0 g, to 0.01 g at most.", nameof(d.QuantityGrams));
        }

        if (d.PieceCount is < 1 or > DeliverySplit.MaxPieces)
        {
            return Error.Validation(
                "Samples.PieceCount", $"Enter 1 to {DeliverySplit.MaxPieces} pieces.", nameof(d.PieceCount));
        }

        if (d.PieceWeights.Count == 0)
        {
            return d.QuantityGrams / d.PieceCount < DeliverySplit.Step
                ? Error.Validation("Samples.PieceTooSmall", "Each piece must weigh at least 0.01 g. Use fewer pieces.", nameof(d.PieceCount))
                : null;
        }

        if (d.PieceWeights.Count != d.PieceCount)
        {
            return Error.Validation(
                "Samples.WeightCount",
                $"Enter one weight per piece: {d.PieceCount} pieces, {d.PieceWeights.Count} weights.",
                "PieceWeights");
        }

        if (d.PieceWeights.Any(w => !DeliverySplit.IsValidQuantity(w)))
        {
            return Error.Validation("Samples.PieceWeight", "Each piece weight must be above 0 g, to 0.01 g at most.", "PieceWeights");
        }

        var sum = d.PieceWeights.Sum();
        return DeliverySplit.AddsUpTo(d.QuantityGrams, d.PieceWeights)
            ? null
            : Error.Validation(
                "Samples.WeightsDontAddUp",
                string.Create(
                    System.Globalization.CultureInfo.InvariantCulture,
                    $"The piece weights add up to {sum:N2} g, not {d.QuantityGrams:N2} g. Correct a weight or the quantity."),
                "PieceWeights");
    }

    /// <summary>The places active samples take on the rack. Discarded samples free theirs.</summary>
    private static IEnumerable<ShelfAddress> Occupied(IEnumerable<SampleDetailsDto> all) => all
        .Where(s => s.Status == SampleStatus.Active && s.ShelfLocation is not null)
        .Select(s => ShelfAddress.TryParse(s.ShelfLocation, out var a) ? a : (ShelfAddress?)null)
        .OfType<ShelfAddress>();

    /// <summary>
    /// The place for a sample's first delivery (location rule 2). Discarded samples don't occupy a cell.
    /// </summary>
    private static Result<string> Shelve(string? location, List<SampleDetailsDto> all)
    {
        if (string.IsNullOrWhiteSpace(location))
        {
            return Result<string>.Failure(Error.Validation(
                "Samples.ShelfRequired", "Choose where the sample goes on the rack.", "ShelfLocation"));
        }

        if (!ShelfAddress.TryParse(location, out var wanted))
        {
            return Result<string>.Failure(Error.Validation(
                "Samples.ShelfFormat", "Choose a cell from the list, A1 to J5.", "ShelfLocation"));
        }

        return wanted.PlaceAmong(Occupied(all)) is { } place
            ? Result<string>.Success(place.ToString())
            : Result<string>.Failure(Error.Validation(
                "Samples.ShelfTaken",
                wanted.Sublevel is null
                    ? $"{wanted} is full: it already holds 6 samples. Choose another cell."
                    : $"{wanted} was just taken. Choose {wanted.Cell} again to get its next free place, or another cell.",
                "ShelfLocation"));
    }

    /// <summary>The sample with the new pieces (numbered on from the last one), a history entry and, if new, its place.</summary>
    private SampleDetailsDto WithDelivery(SampleDetailsDto current, ReceiveDeliveryCommand d, string place, List<SampleDetailsDto> all)
    {
        var serial = string.Create(
            System.Globalization.CultureInfo.InvariantCulture,
            $"SN-{d.ReceivedOn:yy}-{all.SelectMany(s => s.Pieces).Select(p => SerialNumber(p.SerialNumber)).DefaultIfEmpty(0).Max() + 1:0000}");
        var weights = d.PieceWeights.Count == 0 ? DeliverySplit.Equal(d.QuantityGrams, d.PieceCount) : d.PieceWeights;
        var firstNumber = current.Pieces.Count == 0 ? 1 : current.Pieces.Max(p => p.Number) + 1;
        var batch = d.Batch.Trim();
        var pieces = weights.Select((grams, i) => new SamplePieceDto(
            firstNumber + i, serial, batch, d.ReceivedOn, d.ExpiresOn, grams, grams, PieceState.InStock, null));

        var received = new SampleTransactionDto(
            d.ReceivedOn, "Received", d.QuantityGrams, $"{d.PieceCount} {(d.PieceCount == 1 ? "piece" : "pieces")}, serial {serial}, batch {batch}", UserName);
        IReadOnlyList<SampleLocationDto> locations = current.ShelfLocation is null
            ? [new SampleLocationDto(d.ReceivedOn, place, UserName, "Shelved on receipt"), .. current.Locations]
            : current.Locations;

        return current with
        {
            Pieces = [.. current.Pieces, .. pieces],
            Transactions = [received, .. current.Transactions],
            Locations = locations,
            ShelfLocation = place,
            Audit = current.Audit with { ModifiedBy = UserName, ModifiedAtUtc = clock.UtcNow },
            RowVersion = store.NextVersion(),
        };
    }

    private static int SerialNumber(string serial) =>
        int.TryParse(serial.AsSpan(serial.LastIndexOf('-') + 1), System.Globalization.CultureInfo.InvariantCulture, out var n) ? n : 0;

    /// <summary>Sample rules 2 and 3, and the INCI composition: what the form can't check on its own.</summary>
    private static Error? CheckFields(SampleFields fields)
    {
        if (fields.Category == SampleCategory.Fragrance && fields.Orientation is null)
        {
            return Error.Validation(
                "Samples.OrientationRequired", "Choose the fragrance orientation.", nameof(SampleFields.Orientation));
        }

        if (fields.IngredientIds.Count == 0)
        {
            return Error.Validation(
                "Samples.NoIngredients", "Choose at least one INCI ingredient.", nameof(SampleFields.IngredientIds));
        }

        if (fields.IngredientIds.Any(id => SeedData.Ingredients.All(i => i.IngredientId != id)))
        {
            return Error.Validation(
                "Samples.UnknownIngredient", "Choose INCI ingredients from the Ingredient List.", nameof(SampleFields.IngredientIds));
        }

        return UnknownEntry(SeedData.Suppliers, fields.SupplierId, "supplier", nameof(SampleFields.SupplierId))
            ?? UnknownEntry(SeedData.Functions, fields.FunctionId, "function", nameof(SampleFields.FunctionId))
            ?? UnknownEntry(SeedData.PhysicalForms, fields.PhysicalFormId, "physical form", nameof(SampleFields.PhysicalFormId))
            ?? UnknownEntry(SeedData.Projects, fields.ProjectId, "project", nameof(SampleFields.ProjectId));
    }

    private static Error? UnknownEntry(IReadOnlyList<LookupItemDto> list, int id, string noun, string field) =>
        list.Any(e => e.Id == id)
            ? null
            : Error.Validation("Samples.UnknownListEntry", $"Choose a {noun} from the list.", field);

    /// <summary>The sample from the form's fields. Orientation is kept only for Fragrance (sample rule 2).</summary>
    private static SampleDetailsDto Build(SampleFields f, int id, string code, AuditInfo audit, byte[] rowVersion) => new()
    {
        Id = id,
        Code = code,
        RmName = f.RmName.Trim(),
        Status = SampleStatus.Active,
        Category = f.Category,
        Orientation = f.Category == SampleCategory.Fragrance ? f.Orientation : null,
        Source = f.Source,
        Supplier = SeedData.Suppliers.First(e => e.Id == f.SupplierId),
        Function = SeedData.Functions.First(e => e.Id == f.FunctionId),
        PhysicalForm = SeedData.PhysicalForms.First(e => e.Id == f.PhysicalFormId),
        Project = SeedData.Projects.First(e => e.Id == f.ProjectId),
        HazardClass = f.HazardClass,
        DocumentsAvailable = f.DocumentsAvailable,
        NetWeightGrams = f.NetWeightGrams,
        Ingredients = [.. f.IngredientIds.Distinct().Select(i => SeedData.Ingredients.First(x => x.IngredientId == i))],
        Audit = audit,
        RowVersion = rowVersion,
    };

    private static bool Matches(SampleDetailsDto s, string term)
    {
        string?[] values =
        [
            s.Code, s.RmName, s.Supplier.Name, s.Function.Name, s.PhysicalForm.Name, s.Project.Name,
            Display(s.Category), s.Orientation?.ToString(), s.Source.ToString(),
        ];
        return values.Any(v => v?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false)
            || s.Pieces.Any(p => p.Batch.Contains(term, StringComparison.OrdinalIgnoreCase)
                || p.SerialNumber.Contains(term, StringComparison.OrdinalIgnoreCase))
            || s.Ingredients.Any(i => i.InciName.Contains(term, StringComparison.OrdinalIgnoreCase));
    }

    private static IEnumerable<SampleDetailsDto> Sort(IEnumerable<SampleDetailsDto> rows, SampleListQuery query)
    {
        // Newest first unless the user picks a column (Sample Library default).
        var sort = query.Sort ?? SampleListQuery.SortByCreated;
        var desc = query.Sort is null || query.Desc;
        IOrderedEnumerable<SampleDetailsDto> ordered = sort.ToUpperInvariant() switch
        {
            "NAME" => Order(rows, s => s.RmName, desc),
            "CATEGORY" => Order(rows, s => Display(s.Category), desc),
            "SUPPLIER" => Order(rows, s => s.Supplier.Name, desc),
            "REMAINING" => desc ? rows.OrderByDescending(s => s.RemainingGrams) : rows.OrderBy(s => s.RemainingGrams),
            "RECEIVED" => desc ? rows.OrderByDescending(s => s.FirstReceivedOn) : rows.OrderBy(s => s.FirstReceivedOn),
            "EXPIRES" => desc ? rows.OrderByDescending(s => s.ExpiresOn) : rows.OrderBy(s => s.ExpiresOn),
            "CODE" => Order(rows, s => s.Code, desc),
            _ => desc ? rows.OrderByDescending(s => s.Audit.CreatedAtUtc) : rows.OrderBy(s => s.Audit.CreatedAtUtc),
        };
        return ordered.ThenBy(s => s.Code, StringComparer.Ordinal);
    }

    private static IOrderedEnumerable<SampleDetailsDto> Order(IEnumerable<SampleDetailsDto> rows, Func<SampleDetailsDto, string> key, bool desc) =>
        desc ? rows.OrderByDescending(key, StringComparer.OrdinalIgnoreCase) : rows.OrderBy(key, StringComparer.OrdinalIgnoreCase);

    private static SampleListItemDto ToListItem(SampleDetailsDto s, DateOnly today) => new(
        s.Id, s.Code, s.RmName, s.Category, s.Orientation, s.Supplier.Name, s.RemainingGrams, s.FirstReceivedOn, s.ExpiresOn,
        s.Status == SampleStatus.Discarded, s.ExpiredPieces(today));

    private static string Display(SampleCategory category) =>
        category == SampleCategory.EssentialOils ? "Essential Oils" : category.ToString();

    private static int CodeNumber(string code) =>
        int.TryParse(code.AsSpan(3), System.Globalization.CultureInfo.InvariantCulture, out var number) ? number : 0;

    /// <summary>The in-memory samples, shared by every request (registered as a singleton).</summary>
    internal sealed class Store
    {
        private readonly Lock _lock = new();
        private readonly List<SampleDetailsDto> _samples;
        private readonly List<StoredRequest> _requests;
        private long _version;

        public Store()
        {
            _samples = [.. SeedData.Samples(NextVersion)];
            _requests = [.. SeedData.Requests()];
        }

        /// <summary>Samples and requests at one moment, for reading both together.</summary>
        public (List<SampleDetailsDto> Samples, List<StoredRequest> Requests) SnapshotAll()
        {
            lock (_lock)
            {
                return ([.. _samples], [.. _requests]);
            }
        }

        /// <summary>Changes samples and requests together, or not at all (receiving rule 8).</summary>
        public T Write<T>(Func<List<SampleDetailsDto>, List<StoredRequest>, T> change)
        {
            ArgumentNullException.ThrowIfNull(change);
            lock (_lock)
            {
                return change(_samples, _requests);
            }
        }

        public List<SampleDetailsDto> Snapshot()
        {
            lock (_lock)
            {
                return [.. _samples];
            }
        }

        public SampleDetailsDto? Find(int id)
        {
            lock (_lock)
            {
                return _samples.Find(s => s.Id == id);
            }
        }

        public T Write<T>(Func<List<SampleDetailsDto>, T> change)
        {
            ArgumentNullException.ThrowIfNull(change);
            lock (_lock)
            {
                return change(_samples);
            }
        }

        public byte[] NextVersion() => BitConverter.GetBytes(Interlocked.Increment(ref _version));
    }

    /// <summary>A request as the store keeps it; screens get <see cref="PieceRequestDto"/> with the sample joined in.</summary>
    internal sealed record StoredRequest(
        int Id,
        int SampleId,
        int PieceNumber,
        string RequestedBy,
        DateOnly RequestedOn,
        string? Purpose,
        PieceRequestStatus Status,
        string? AnsweredBy = null,
        DateOnly? AnsweredOn = null,
        string? Reason = null,
        decimal? UsedGrams = null);

    /// <summary>Invented sample data: no real material, supplier, batch or person.</summary>
    internal static class SeedData
    {
        public const string Keeper = "Nadia Ferro";

        public static readonly IReadOnlyList<LookupItemDto> Suppliers = Lookups(
            "Bluefen Chemicals", "Halcyon Aromatics", "Meridian Extracts", "Northwind Botanicals", "Orchard & Pine", "Saltmarsh Labs");

        public static readonly IReadOnlyList<LookupItemDto> Functions = Lookups(
            "Emollient", "Emulsifier", "Fixative", "Fragrance", "Humectant", "Preservative", "Thickener");

        public static readonly IReadOnlyList<LookupItemDto> PhysicalForms = Lookups(
            "Flakes", "Liquid", "Paste", "Pellets", "Powder", "Solid", "Wax");

        public static readonly IReadOnlyList<LookupItemDto> Projects = Lookups("Bare Skin", "Core Range", "Night Garden", "Spring Mist");

        public static readonly IReadOnlyList<SampleIngredientDto> Ingredients =
        [
            new(1, "INCI0001", "Lunaria Seed Ester"), new(2, "INCI0002", "Caprylyl Glacierate"),
            new(3, "INCI0003", "Polyglyceryl-7 Moonate"), new(4, "INCI0004", "Sodium Fernsulfate"),
            new(5, "INCI0005", "Hexyl Driftwoodate"), new(6, "INCI0006", "Cetearyl Amberol"),
            new(7, "INCI0007", "Velutine Glycol"), new(8, "INCI0008", "Zinc Marisol Oxide"),
            new(9, "INCI0009", "Opaline Silica"), new(10, "INCI0010", "Tidal Kelp Ferment"),
            new(11, "INCI0011", "Isoamyl Corallate"), new(12, "INCI0012", "Cocoyl Hollowate"),
        ];

        public static readonly IReadOnlyList<string> Formulators = ["Joel Marsh", "Lea Brandt", "Omar Selim", "Rina Takeda"];

        private static readonly string[] _formulators = ["Joel Marsh", "Rina Takeda", "Omar Selim", "Lea Brandt"];

        /// <summary>What has happened to a seeded sample, so every state the screens show is in the data.</summary>
        private enum Story
        {
            Plain,
            InUse,
            ZeroStock,
            Discarded,
            NoDeliveryYet,
        }

        private sealed record Seed(
            string Name,
            SampleCategory Category,
            FragranceOrientation? Orientation,
            SampleSource Source,
            int Supplier,
            int Function,
            int Form,
            int Project,
            HazardClass Hazard,
            int Pieces,
            decimal PieceGrams,
            string Shelf,
            Story Story);

        // Oldest first: SL-0101 … SL-0118.
        private static readonly Seed[] _seeds =
        [
            new("Lotus Water Extract", SampleCategory.Extract, null, SampleSource.Natural, 3, 5, 2, 2, HazardClass.NonHazardous, 2, 25, "G1-2", Story.Discarded),
            new("Cedar Mist Base", SampleCategory.Fragrance, FragranceOrientation.Woody, SampleSource.Synthetic, 2, 4, 2, 3, HazardClass.Hazardous, 3, 25, "I1-1", Story.InUse),
            new("Glacier Mint Oil", SampleCategory.EssentialOils, null, SampleSource.Natural, 4, 4, 2, 4, HazardClass.Hazardous, 3, 25, "J4-1", Story.Plain),
            new("Sunbleached Cotton Wax", SampleCategory.Wax, null, SampleSource.Organic, 5, 7, 6, 1, HazardClass.NonHazardous, 3, 50, "G3-1", Story.Plain),
            new("Amber Dune Resin", SampleCategory.Fragrance, FragranceOrientation.Oriental, SampleSource.Natural, 2, 3, 6, 3, HazardClass.NonHazardous, 2, 50, "J1-1", Story.Plain),
            new("Wild Thyme Distillate", SampleCategory.Herbs, null, SampleSource.Organic, 4, 4, 2, 3, HazardClass.Hazardous, 2, 25, "G2-1", Story.ZeroStock),
            new("Velvet Fig Accord", SampleCategory.Fragrance, FragranceOrientation.Fruity, SampleSource.Synthetic, 2, 4, 2, 4, HazardClass.Hazardous, 4, 25, "I2-1", Story.InUse),
            new("Copper Clay Colorant", SampleCategory.Colorant, null, SampleSource.Natural, 6, 7, 5, 2, HazardClass.NonHazardous, 2, 25, "G4-1", Story.Plain),
            new("Pearl Silk Emulsifier", SampleCategory.Chemicals, null, SampleSource.Synthetic, 1, 2, 3, 1, HazardClass.Hazardous, 3, 25, "B1-3", Story.InUse),
            new("Citrine Peel Oil", SampleCategory.Fragrance, FragranceOrientation.Citrus, SampleSource.Natural, 2, 4, 2, 3, HazardClass.Hazardous, 2, 25, "H3-1", Story.Plain),
            new("Hazel Cream Butter", SampleCategory.Oils, null, SampleSource.Organic, 5, 1, 6, 1, HazardClass.NonHazardous, 5, 50, "F3-1", Story.Plain),
            new("Rainleaf Hydrosol", SampleCategory.Extract, null, SampleSource.Natural, 3, 5, 2, 4, HazardClass.NonHazardous, 3, 50, "G1-1", Story.InUse),
            new("Moonrice Powder", SampleCategory.Chemicals, null, SampleSource.Natural, 3, 7, 5, 2, HazardClass.NonHazardous, 2, 50, "C3-2", Story.Plain),
            new("Saffron Ember Accord", SampleCategory.Fragrance, FragranceOrientation.Spicy, SampleSource.Synthetic, 2, 4, 2, 3, HazardClass.Hazardous, 2, 25, "H4-1", Story.ZeroStock),
            new("Basalt Mineral Blend", SampleCategory.Chemicals, null, SampleSource.Synthetic, 1, 7, 5, 2, HazardClass.NonHazardous, 4, 50, "A2-1", Story.Plain),
            new("Orchid Veil Accord", SampleCategory.Fragrance, FragranceOrientation.Floral, SampleSource.Synthetic, 2, 4, 2, 4, HazardClass.Hazardous, 3, 25, "H5-2", Story.Plain),
            new("Driftwood Smoke Accord", SampleCategory.Fragrance, FragranceOrientation.Woody, SampleSource.Synthetic, 2, 3, 2, 3, HazardClass.Hazardous, 2, 25, "I1-2", Story.Discarded),
            new("Kelp Silk Gel", SampleCategory.Extract, null, SampleSource.Organic, 3, 5, 3, 1, HazardClass.NonHazardous, 0, 0, string.Empty, Story.NoDeliveryYet),
        ];

        public static IEnumerable<SampleDetailsDto> Samples(Func<byte[]> nextVersion)
        {
            for (var i = 0; i < _seeds.Length; i++)
            {
                var seed = _seeds[i];
                var created = new DateOnly(2026, 6, 1).AddDays(i * 11);
                var pieces = Pieces(seed, i, created);
                yield return new SampleDetailsDto
                {
                    Id = i + 1,
                    Code = $"SL-{101 + i:0000}",
                    RmName = seed.Name,
                    Status = seed.Story == Story.Discarded ? SampleStatus.Discarded : SampleStatus.Active,
                    Category = seed.Category,
                    Orientation = seed.Orientation,
                    Source = seed.Source,
                    Supplier = Suppliers[seed.Supplier - 1],
                    Function = Functions[seed.Function - 1],
                    PhysicalForm = PhysicalForms[seed.Form - 1],
                    Project = Projects[seed.Project - 1],
                    HazardClass = seed.Hazard,
                    DocumentsAvailable = i % 4 != 3,
                    NetWeightGrams = seed.Pieces == 0 ? null : seed.PieceGrams,
                    ShelfLocation = seed.Story == Story.NoDeliveryYet ? null : seed.Shelf,
                    Ingredients = [Ingredients[i % Ingredients.Count], Ingredients[(i + 5) % Ingredients.Count]],
                    Pieces = pieces,
                    Transactions = Transactions(seed, pieces, created),
                    Locations = seed.Story == Story.NoDeliveryYet ? [] :
                    [
                        new(created, seed.Shelf, Keeper, "Shelved on receipt"),
                        new(created, "Receiving bench", Keeper, null),
                    ],
                    Discard = seed.Story == Story.Discarded
                        ? new SampleDiscardDto("Invented reason: past expiry.", Keeper, created.AddDays(200).ToDateTime(new TimeOnly(9, 0), DateTimeKind.Utc))
                        : null,
                    Audit = new AuditInfo(Keeper, created.ToDateTime(new TimeOnly(8, 30), DateTimeKind.Utc), null, null),
                    RowVersion = nextVersion(),
                };
            }
        }

        private static List<SamplePieceDto> Pieces(Seed seed, int i, DateOnly received)
        {
            var serial = $"SN-26-{(i + 1) * 7:0000}";
            var batch = $"B-{2200 + (i * 37):0000}";
            // SL-0103's pieces are past their expiry, so issuing expired stock (D5) can be tried.
            var expires = i == 2 ? received.AddMonths(5) : received.AddMonths(6 + (i % 4 * 3));
            return [.. Enumerable.Range(1, seed.Pieces).Select(n =>
            {
                var (remaining, state, holder) = (seed.Story, n) switch
                {
                    (Story.ZeroStock, _) => (0m, PieceState.Depleted, (string?)null),
                    (Story.InUse, 1) => (0m, PieceState.Depleted, null),
                    (Story.InUse, 2) => (seed.PieceGrams - 6.6m, PieceState.CheckedOut, _formulators[i % _formulators.Length]),
                    _ => (seed.PieceGrams, PieceState.InStock, null),
                };
                return new SamplePieceDto(
                    n, serial, batch, received, expires, seed.PieceGrams, remaining, state, holder, holder is null ? null : CheckedOutOn(received, n));
            })];
        }

        private static List<SampleTransactionDto> Transactions(Seed seed, List<SamplePieceDto> pieces, DateOnly received)
        {
            if (pieces.Count == 0)
            {
                return [];
            }

            List<SampleTransactionDto> history =
                [new(received, "Received", pieces.Sum(p => p.ReceivedGrams), $"{pieces.Count} pieces", Keeper)];
            foreach (var piece in pieces.Where(p => p.State != PieceState.InStock))
            {
                var holder = piece.HeldBy ?? _formulators[piece.Number % _formulators.Length];
                var out_ = CheckedOutOn(received, piece.Number);
                history.Add(new(out_, "Checked out", piece.ReceivedGrams, $"Piece #{piece.Number} to {holder}", Keeper));
                if (piece.State == PieceState.CheckedOut)
                {
                    continue;
                }

                history.Add(new(
                    out_.AddDays(8), "Returned", piece.ReceivedGrams, $"Piece #{piece.Number} returned by {holder}, {piece.ReceivedGrams:N2} g used, nothing left, piece depleted", Keeper));
            }

            return [.. history.OrderByDescending(t => t.On)];
        }

        private static DateOnly CheckedOutOn(DateOnly received, int piece) => received.AddDays(10 + (piece * 7));

        /// <summary>
        /// Three waiting (one on an expired piece of SL-0103) and two answered. Pieces SL-0104 #1, SL-0103 #3 and
        /// SL-0112 #3 are requested.
        /// </summary>
        public static IEnumerable<StoredRequest> Requests() =>
        [
            new(1, 13, 2, "Rina Takeda", new(2026, 12, 6), null, PieceRequestStatus.Rejected, Keeper, new(2026, 12, 6), "Invented reason: kept for the stability study."),
            new(2, 2, 1, "Lea Brandt", new(2026, 6, 28), "Invented purpose: fragrance trial", PieceRequestStatus.Returned, Keeper, CheckedOutOn(new(2026, 6, 12), 1), null, 25m),
            new(3, 12, 3, "Omar Selim", new(2026, 12, 9), null, PieceRequestStatus.Pending),
            new(4, 3, 3, "Lea Brandt", new(2026, 12, 9), "Invented purpose: cooling gel benchmark", PieceRequestStatus.Pending),
            new(5, 4, 1, "Rina Takeda", new(2026, 12, 10), "Invented purpose: trial batch for Spring Mist", PieceRequestStatus.Pending),
        ];

        private static List<LookupItemDto> Lookups(params string[] names) =>
            [.. names.Select((name, index) => new LookupItemDto(index + 1, name))];
    }
}
