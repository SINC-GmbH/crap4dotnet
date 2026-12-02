# Coding guidelines

These rules apply to every change, from people and from AI agents.

## Write a test first

A bug fix starts with a test that shows the bug. A new scoring rule starts
with a test that pins the expected score.

## Keep every function below a CRAP score of 5

Run the tool against its own solution before you open a pull request:

```bash
dotnet run --project src/Crap4Dotnet.Cli --
```

This runs the tests with coverage, prints the report sorted worst-first, and
writes `.metrics/crap.json`.

If your change pushes a function to 5 or above, split it or add tests. The
`qa` job in CI runs the tool with `--crap-threshold 5` and fails a pull request
that adds a function above 5; see `CONTRIBUTING.md` for the exact command.
