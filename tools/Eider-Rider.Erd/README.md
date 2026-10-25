# Database ER diagram

Generate a Mermaid ER diagram from the Entity Framework Core model configured in
`EiderRiderDbContext`:

```sh
dotnet run --project tools/Eider-Rider.Erd
```

The command writes `docs/database-erd.mmd`. To choose a different output path,
pass it as the only argument:

```sh
dotnet run --project tools/Eider-Rider.Erd -- path/to/diagram.mmd
```

The model is read from EF Core metadata, so no running database or database
credentials are needed. The generated `.mmd` file can be previewed by Mermaid
compatible Markdown viewers.
