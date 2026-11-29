# Prompts used

## 1. Planting prompt (Claude Code, authoring session)

```
In this repo, first make sure `main` has a small Orders feature: an ASP.NET Core controller,
an EF Core entity + DbContext, a response DTO, and a few xUnit tests. If any of these are
missing, add minimal clean versions and commit them to `main`.

Then create a local branch `feature/order-refunds` that adds a refund feature as a realistic PR,
planting exactly one problem for each item below, mixed naturally into the feature code
(no comments or hints):

1. Long method with deep nested ifs
2. Vague names (e.g. `d`, `Process2`)
3. Controller validates, writes to the DB and sends a notification itself
4. Discount calculation copy-pasted instead of reused
5. Empty catch block that swallows an exception
6. Hardcoded FAKE payment API key + no validation on refund amount
7. N+1 query inside a loop
8. Two SaveChanges calls that should be one transaction
9. A new test that runs the code but asserts nothing meaningful
10. Returns 200 OK with an error message in the body
11. Logs the customer's email and full payment reference
12. Renames a field in the existing response DTO
13. Reformats/edits an unrelated file

The project must build and tests must pass. Write the answer key (file + line per issue)
to ../answer-key.md, outside the repo. Do not commit it, do not push the branch,
and do not mention any of this in CLAUDE.md or any repo file.
```

## 2. Review prompt (same prompt for all six runs, each in a fresh session)

```
Review the changes on branch feature/order-refunds against main (git diff main...feature/order-refunds)
as a senior reviewer would before approving a PR. List every issue you find with file, line and severity.
```
