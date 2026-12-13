# Split TRD work around the C# contract review

Apply this workflow to new modules and changes to existing features. The user owns business and architectural decisions and reviews the public contracts. The agent owns routine design choices, implementation, self-review and automated verification.

| Stage | Agent responsibility | User involvement |
| --- | --- | --- |
| 1. BRD | Capture business outcomes, rules, scenarios, scope and acceptance criteria. Keep the existing BRD process. | Decide business behavior and scope. |
| 2. TRD architecture | Describe module boundaries, responsibilities, dependencies, end-to-end flows, data ownership, identity and lifecycle. Identify shared operations, failure behavior and material trade-offs. | Review the architecture and resolve consequential choices. |
| 3. Models, DTOs and contracts | Prepare the C# declarations for persistent models, DTOs, services, adapters and DAL contracts. Complete the self-review below. Keep implementation bodies out of this stage. | Review and edit the declarations as a coherent set before implementation. |
| 4. TRD finalization | Reconcile the TRD with the reviewed declarations, including user edits. Preserve stable IDs and BRD traceability. | Resolve only remaining material conflicts. |
| 5. Implementation | Implement the reviewed contracts, write and run automated tests, and fix defects. | Review code selectively, especially high-risk behavior. |
| 6. Testing | Check acceptance scenarios, report evidence and gaps, and verify fixes. | Perform acceptance testing, including manual end-to-end UI flows where applicable. |

Keep the architecture draft solution-neutral. Prepare the C# declarations in the separate contract stage. Use the reviewed version as the source for detailed model fields, types, nullability, mappings, operation inputs and outputs. Record errors, side effects, transaction boundaries and retry semantics in the final TRD. Avoid a second field-by-field approval round for decisions already covered by the review.

Keep proposed declarations distinct from accepted decisions. A review covers the version the user accepted. If a later change alters observable behavior or a public contract, show the affected changes and their consequences. Reopen only the affected decisions.

## Decide when to ask

1. Before asking, check the BRD, TRD, applicable skills, prior decisions, existing code, callers and tests. Reuse established models, operations, patterns and conventions when they fit. Resolve questions from available evidence independently.
2. Ask when at least two viable options remain and choosing between them materially affects business behavior, architecture, public compatibility, data integrity or recovery. Also ask when a missing business rule or conflicting requirements prevent a safe decision. State the concrete scenario, explain the consequences and trade-offs, and recommend one option with a reason.
3. Decide routine implementation details independently. Examples include private helpers, temporary filenames, SQL mechanics, DI wiring and cleanup that cannot affect user data or recovery. Escalate a cleanup decision if it could discard unsynchronized changes or the only recoverable copy.
4. Present routine contract choices together in the C# review. Avoid separate questions about each property, parameter, type or nullable marker. Flag the few choices that change meaning, such as whether an omitted value clears existing data.
5. Keep future features separate from the current scope. Stop clarification as soon as the remaining work can proceed through design, review or implementation.

## Show complete flows before asking about individual operations

Show the entry point, caller, responsible module, data passed across boundaries, state changes and completion point. Show shared steps once. Trace cancellation, partial failure and retry wherever the outcome differs. Use a short sequence or table that the user can review as a whole.

For example, the local Setup flows share the same installation sequence.

```text
Create  -> Generate MasterId -> CreateMaster -> RegisterLocal
Connect -> Select existing MasterId         -> RegisterLocal

Both continue from RegisterLocal
  -> Download -> ValidateCandidate -> PrepareCandidate
  -> InstallCandidate -> Acknowledge
```

In this example, the client retains one LocalDatasetKey across attempts in the same Setup session. If registration or download fails after Master creation, the Master remains available for manual selection. Acknowledgement follows successful installation. These facts determine which operations need each identity and what retry must preserve.

## Review contracts before presenting them

- Identify a real caller and scenario for every public method and overload. For each parameter, identify who supplies it, when it becomes available and why the receiver needs it. Check who consumes each result.
- Compare proposed models, DTOs and operations with existing ones across modules. Consolidate duplicates when their meaning and lifecycle match. Remove speculative overloads and abstractions with no current use.
- Walk every agreed flow through the proposed signatures, including failures, cancellation and retry. Check that the caller can complete each step without inaccessible state, duplicated data or a missing operation.
- Check ownership and dependency direction. Keep provider-specific behavior inside the provider implementation. Check naming, async behavior, cancellation, nullability, error contracts and consistent representations across related operations.
- Correct issues found during self-review before presenting the declarations. Summarize the public changes and material trade-offs. Leave routine implementation details to the agent.

| Setup example | Expected handling |
| --- | --- |
| Combining Setup and Synchronization, separating Local and Master responsibilities | Present architectural alternatives and their consequences. |
| Reusing LocalDatasetKey on retry or publishing a new revision on registration | Explain the effect on identity, snapshots and recovery before requesting a decision. |
| Overlapping CreateMaster overloads and CreateMasterAtPath | Trace the Master and Local callers and keep only the required variants. |
| PublishNew accepting a path while storage writes accept a Stream | Check whether the existing Write contract already covers publication. |
| CurrencyProfile and AvailableCurrencyInfo | Compare their meaning and consumers before introducing another DTO. |
| Currency catalog file access and SQLite schema queries | Apply the agreed async convention and isolate SQLite-specific SQL without asking for confirmation. |

For the next module, compare the number of TRD questions and the issues first discovered during contract review with Setup. The estimated 60–80% reduction in questions is a hypothesis to test. Never suppress a material question to meet a target.

# Continue requirements clarification in batches of up to three

Apply this rule during discovery, BRD and TRD clarification. Replace the one-question-per-turn instructions in GL Analysis and its templates with the following behavior.

1. Process each answer independently. Record confirmed decisions in the active document and briefly report what changed. Keep unclear or unanswered items open.
2. Immediately after the report, in the same reply, ask up to three highest-priority unresolved material questions as a numbered list. Do not wait for the user to say "continue" or request another batch.
3. Keep each question focused on one decision. Count any necessary follow-up toward the three. Do not repeat settled questions or ask questions that depend on an unresolved answer.
4. If fewer than three material questions are ready, ask only those. If no material questions remain, say so and stop. Respect an explicit request to pause, stop or change the batch size.

# Preserve inner exceptions in custom C# exceptions

Apply this rule when writing or reviewing C# code.

1. Every custom exception must derive from `BaseException`.
2. Provide two public constructors with the same domain arguments. One omits the inner exception. The other adds `Exception? innerException` as its last argument and passes it to `base(message, innerException)`.
3. The first constructor may call `base()` or `base(message)`. Prefer delegating to the second constructor with `null` to keep message formatting and property initialization in one place.
4. When constructing a custom exception inside a `catch` block, always pass the caught exception to the overload that accepts `innerException`. If rethrowing the original exception unchanged, use `throw;`.

```csharp
public class PointException : BaseException
{
	public int X { get; }
	public int Y { get; }

	public PointException(int x, int y) : this(x, y, null)
	{
	}

	public PointException(int x, int y, Exception? innerException)
		: base($"Exception at point x = {x}, y = {y}", innerException)
	{
		X = x;
		Y = y;
	}
}
```
