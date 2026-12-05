# C# Parameter and Argument Layout

Apply this rule to both method/function declarations and calls, including constructors:

- **0–2 parameters or arguments:** keep the declaration signature or call on one line.
- **3 or more parameters or arguments:** place each parameter or argument on its own line. Put the opening parenthesis after the name and start the first parameter or argument on the next line.
- Count all parameters or arguments, including optional parameters, named arguments and cancellation tokens.
- Apply the rule based on the count, regardless of whether the text fits on one line.

## Examples

```csharp
public void Update(Guid id, string name)
Update(id, name);

public void Update(
    Guid id,
    string name,
    CancellationToken cancellationToken)

Update(
    id,
    name,
    cancellationToken);

JsonSerializerOptionsFactory.Create(
    isWriteIndented: false,
    isPropertyNameCaseInsensitive: false,
    isCamelCase: false,
    isEnumConvertToString: false);
```

Declaration examples show signatures only; method bodies are omitted.
