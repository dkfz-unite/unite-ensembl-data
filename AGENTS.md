# UNITE repository instructions

Before changing this repository, read the shared UNITE instructions and
relevant project documentation maintained in
[dkfz-unite/.github](https://github.com/dkfz-unite/.github/blob/main/README.md).

1. Prefer the local shared checkout: `../unite-meta/AGENTS.md`, relative to this
   repository root. A sibling `.github/AGENTS.md` or a user-provided path is also
   valid. Resolve its document links relative to that shared checkout.
2. Read the shared `AGENTS.md`, project overview, repository map, and topic
   documents relevant to the task, following the shared README's task index.
3. If no shared checkout is accessible, use the GitHub versions beginning with
   [shared AGENTS.md](https://github.com/dkfz-unite/.github/blob/main/AGENTS.md).
   If those are unavailable too, report the missing context and proceed only
   with what local documentation/code establishes; do not invent shared rules.
4. Read this repository's README and relevant local docs; inspect Git status.
   More specific instructions here supplement the shared guidance.

Keep common rules in `.github`; keep component details in this repository.

## Build and dependencies

The projects target .NET 11 (`net11.0`) and the Dockerfile uses the
`aspnet:11.0`/`sdk:11.0` images (liftOver comes from a conda stage), so local
builds need the .NET 11 SDK:

```sh
dotnet build Ensembl.Data.slnx
```

- Database access uses Oracle's `MySql.EntityFrameworkCore` 10.0.x (EF Core 10).
  There is no stable EF Core 11 MySQL provider yet; EF Core 10 runs on .NET 11
  and handles the C# 14 `array.Contains(...)` span overload used throughout the
  search services. The local Ensembl server is MySQL 5.6, which the provider
  still serves for the queries used here.
- Compare strings in queries with `==`, not `string.Equals(..., StringComparison)`:
  the provider translates the latter to a `COLLATE` expression it cannot
  type-map (runtime `InvalidOperationException`). Ensembl columns use
  case-insensitive collations, so `==` is already case-insensitive.
- `Unite.Essentials` 2.0.0 (the .NET 11 version), `FluentValidation.AspNetCore`
  11.3.1 for the liftover request validators.
