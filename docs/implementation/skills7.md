# Continue requirements clarification in batches of three

Apply this rule during discovery, BRD and TRD clarification. Replace the one-question-per-turn instructions in GL Analysis and its templates with the following behavior.

1. Process each answer independently. Record confirmed decisions in the active document and briefly report what changed. Keep unclear or unanswered items open.
2. Immediately after the report, in the same reply, ask the next three highest-priority unresolved questions as a numbered list. Do not wait for the user to say "continue" or request another batch.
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
