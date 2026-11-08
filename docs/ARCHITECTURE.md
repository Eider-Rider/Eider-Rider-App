---
config:
  theme: redux
  layout: fixed
---
flowchart LR
 subgraph api["Eider-Rider.Api · ASP.NET Core"]
        endpoints["Punkty końcowe HTTP<br>Samochody · Rezerwacje · Trasy · Użytkownicy"]
        middleware["Autentykacja (JWT)<br>i autoryzacja"]
        mediator["DispatchR mediator"]
  end
 subgraph core["Eider-Rider.Core · Logika biznesowa"]
        handlers["Komendy i zapytania<br>Samochody · Rezerwacje · Trasy · Użytkownicy"]
        routeMatching["RouteMatchingService"]
  end
 subgraph support["Wspólne serwisy"]
        auth["Eider-Rider.Core.Auth<br>TokenService<br>RefreshTokenService"]
        common["Eider-Rider.Core.Common<br>AuthorizedUserProvider<br>opcje · wyjątki"]
  end
 subgraph persistence["Eider-Rider.Persistence"]
        identity["ASP.NET Core Identity"]
        dbContext["EiderRiderDbContext<br>EF Core · Migracje · Dane testowe"]
        model["Encje<br>Samochody · Rezerwacje · Trasy · Użytkownicy"]
  end
    client["Klient HTTP"] --> middleware
    middleware --> endpoints
    endpoints --> mediator
    handlers --> routeMatching & identity & auth & common & dbContext
    identity --> dbContext
    dbContext --> model & database[("PostgreSQL<br>PostGIS · pgRouting")]
    mediator --> handlers
