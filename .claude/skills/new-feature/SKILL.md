---
name: new-feature
description: Scaffold a new BeeSample feature or module (controller, view models, views, service, entity, tests) following the BeeSample feature standard. Use whenever asked to create/add a feature, screen, CRUD, or module.
---

# New BeeSample feature

1. Read `AI_GUIDELINES.md` and `docs/FEATURE_STANDARD.md` in full before anything else.
2. Read the reference implementation (`src/Modules/Ingredients`, `src/Beesline.BeeSample.Web/Areas/Ingredients`, `tests/Beesline.BeeSample.Ingredients.Tests`) and copy its shape.
3. If any of these are missing from the request, ask for them (one question at a time): Module, Feature/Entity names, Stage (A prototype or B functional), fields, grid columns, filters, details tabs, related panel, allowed actions, permissions. Use `docs/prompts/new-feature.md` as the checklist.
4. List every file to be created or changed (exactly FEATURE_STANDARD §2 for the chosen stage) and wait for the user's OK.
5. Generate. Controllers, view models and views must match §3–§5; navigation per §6. No new packages, no custom CSS in feature views, no ViewBag.
6. Build and run tests (including architecture tests). Report results honestly, then walk through the §8 definition-of-done checklist and mark what is done and what is not.
