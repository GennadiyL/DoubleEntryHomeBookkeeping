# Recommendations for GL Dev CSharp skills and architecture checks

These proposals are for the next skills update. They do not change the current project rules.

## Why the checks matter

The first version of `AuthenticationSettings` read configuration, validated values and built a cache path. The first correction moved that behavior into a static loader. Both versions compiled and passed functional tests. Review caught two separate issues with responsibility and dependency injection.

The corrected design keeps `AuthenticationSettings` data-only. The internal `AuthenticationSettingsLoader` implements `IAuthenticationSettingsLoader`, receives `IConfiguration` through its constructor and is registered through DI.

## 1. Put shared rules in gl-dev-csharp-common

Move the following cross-layer rules from `gl-dev-csharp-business` to `gl-dev-csharp-common`. Have layer-specific skills reference the shared rules and retain their own additional constraints.

- Keep contracts, DTOs, persistent models, settings and auxiliary data objects data-only. Simple derived properties are acceptable. Keep configuration access, validation workflows, I/O and service calls outside these objects.
- Put complex behavior behind an interface and resolve the implementation through DI. Keep both types internal when the operation is private to one project. Use constructor injection for dependencies.
- Reserve static helpers for simple, self-contained calculations. Keep DI registration in the composition root. Assess the responsibility of a newly extracted class before making it static.

### C# declarations and formatting

- Declare variable types explicitly. Use `var` only for anonymous types or types containing an anonymous type.
- Limit C# lines to 130 characters, including indentation. Wrap at logical boundaries, such as between arguments or
  conditions. Keep related expressions together and indent continuation lines consistently.
- Apply the same object initializer layout to POCO classes and records. Keep one or two property assignments on
  one line when the full statement fits within 130 characters. If it exceeds the limit, or if the initializer has
  three or more assignments, put each brace on its own line and each property assignment on a separate line.

## 2. Require a final compliance review in AGENTS.md

Proposed instruction for C# implementation tasks:

> Before reporting completion, inspect every changed file, including new untracked files, against the common, architecture and applicable layer-specific skills. Check model responsibilities, static helpers, interfaces, visibility, dependency direction, constructor injection and DI lifetimes. After a correction, review the entire affected diff again, including newly extracted types. Fix violations within scope and rerun affected checks. Report unresolved findings and verification gaps separately from build and test results.

## 3. Add automated architecture tests

Start with rules that have objective pass or fail criteria.

| Rule | Suggested check |
| --- | --- |
| Data-only models | Use Roslyn to flag service dependencies, I/O and workflow methods in designated model types. Allow simple derived properties. |
| Project dependencies | Check project references against the allowed dependency directions. |
| Interfaces and visibility | Check that project-local operations implement their designated interfaces and remain internal. |
| DI registration | Resolve the expected interfaces from the production registration module and verify required lifetimes. |
| Static classes | Flag static loaders and services for review. Allow composition roots and simple pure helpers. |

Run these checks locally and in CI. Use the two earlier versions of `AuthenticationSettings` as negative examples when designing the rules. Keep subjective decisions about complexity in human or agent review.

## 4. Add independent review

Where project instructions authorize delegation, have a separate reviewer agent inspect the full diff and applicable skills independently. Ask it to cite the file, the rule and the specific violation for each finding. The implementing agent should verify findings, fix confirmed issues and repeat the affected checks.

Automated tests provide repeatable enforcement for explicit rules. Independent review covers design decisions that those tests cannot reliably classify.
