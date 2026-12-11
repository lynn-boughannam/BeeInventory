namespace Beesline.BeeSample.SharedKernel.Results;

/// <summary>Kinds of expected failure (AI_GUIDELINES §7). Unexpected failures throw instead.</summary>
public enum ErrorType
{
    Validation,
    NotFound,
    Conflict,
    Forbidden,
}
