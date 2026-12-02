# Eider-Rider
Aplikacja do wyszukiwania wspólnych przejazdów

## Źródło adresów:

https://overpass-turbo.eu/

Dane uzyskane za pomocą zapytania:

```
[out:csv(::lat, ::lon, "addr:street", "addr:housenumber", "addr:postcode", "addr:city"; true; "; ")][timeout:25];

(
  area["name"="powiat wrocławski"]["admin_level"="6"];
)->.searchArea;

node["addr:housenumber"](area.searchArea);

out body 1000;
```

Źródło danych dróg:
https://download.geofabrik.de/europe/poland/dolnoslaskie.html

Dane skonwertowane za pomocą https://osm2po.de/

Należy wykonać następujące komendy po pierwszym uruchomieniu aplikacji:

```
CREATE EXTENSION IF NOT EXISTS postgis;
CREATE EXTENSION IF NOT EXISTS pgrouting
```

```
psql -v ON_ERROR_STOP=1 \
  -h localhost -p 5432 -U postgres -d EiderRider -W \
  -f <path-to-file>/ds_2po_4pgr.sql
```

Jeśli pgrouting wykazuje błędy trzeba upewnić się‚ że wersja jest prawidłowa
```
\c EiderRider
ALTER EXTENSION pgrouting UPDATE TO '4.0.1';
SELECT pgr_version();
```

## Testy backendu

Testy jednostkowe i integracyjne można uruchomić z katalogu głównego repozytorium:

```
dotnet test Eider-Rider.slnx
```

Testy integracyjne API korzystają z osobnego hosta testowego i bazy EF Core InMemory dla
każdego testu. Host konfiguruje endpointy i uwierzytelnianie niezależnie od `Program.cs`;
testy nie weryfikują konfiguracji startowej aplikacji, zapytań PostGIS/pgRouting ani
zachowania relacyjnej bazy danych. Nie wymagają PostgreSQL ani danych produkcyjnych.
