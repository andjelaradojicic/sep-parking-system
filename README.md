## Pokretanje

### Preduslovi

- Docker Desktop sa pokrenutim Docker engine-om.
- .NET 10 SDK (`backend/global.json` zahteva najmanje 10.0.401). Za rad sa EF migracijama: `dotnet tool update -g dotnet-ef --version 10.0.4`.
- Node.js koji podržava Angular 21 (npr. Node 22 LTS od 22.12 ili Node 24 LTS).

### Baza (iz korena repoa)

Pri prvom pokretanju kopirati `.env.example` u `.env` i popuniti lokalne lozinke. Ako baza već radi, koristiti postojeće lozinke: Docker init skripta ih ne menja u postojećem volumenu.

```cmd
docker compose up -d
```

Sa pgAdmin-om:

```cmd
docker compose --profile tools up -d
```

### Backend (iz foldera `backend`)

Pre prvog pokretanja podesiti connection stringove prema odeljku **Baze**. Za PSP kopirati i `backend/src/Psp.Api/.env.example` u `backend/src/Psp.Api/.env` (putanje su iz korena repoa) i popuniti lokalne vrednosti za seed i JWT.

Za Bank API jednom podesiti lokalni `Bank:CardHashKey` prema [uputstvu za banku](backend/src/Bank.Api/README.md). Za Parking API podesiti `Jwt:SigningKey` prema [uputstvu za Parking](frontend/parking-web/README.md#registracija-i-prijava-kt1).

```cmd
dotnet build Sep.slnx && for %p in (Parking.Api Psp.Api Bank.Api) do start "%p" cmd /k "dotnet run --no-build --project src\%p --launch-profile https"
```

### Frontend (iz foldera `frontend`)

Prvi put (iz foldera `frontend`):

```cmd
mkdir .cert
dotnet dev-certs https --trust
dotnet dev-certs https --export-path .cert/localhost.pem --format Pem --no-password
```

Instalirati zavisnosti iz zaključanih verzija (iz foldera `frontend`, u CMD-u):

```cmd
for %p in (parking-web psp-web bank-web) do npm ci --prefix %p
```

```cmd
for %p in (parking-web psp-web bank-web) do start "%p" cmd /k "cd %p && npx ng serve"
```

## Adrese

| Servis      | HTTPS                  | HTTP                  |
| ----------- | ---------------------- | --------------------- |
| Parking.Api | https://localhost:7001 | http://localhost:5001 |
| Psp.Api     | https://localhost:7002 | http://localhost:5002 |
| Bank.Api    | https://localhost:7003 | http://localhost:5003 |
| parking-web | https://localhost:4201 |                       |
| psp-web     | https://localhost:4202 |                       |
| bank-web    | https://localhost:4203 |                       |
| pgAdmin     |                        | http://localhost:5050 |

### Provera pokretanja

- Otvoriti `https://localhost:7001/api/health`, `https://localhost:7002/api/health` i `https://localhost:7003/api/health`. Svaki endpoint treba da vrati `"database": true`.
- `https://localhost:4201/zones` prikazuje parking zone, a `https://localhost:4203` prikazuje odgovor Bank API-ja. PSP više nema health ekran: `https://localhost:4202/admin/login` prikazuje formu za prijavu, a stanje baze proverava se na PSP API-ju.

## Baze

| Baza       | Korisnik     | Lozinka (`.env`)      |
| ---------- | ------------ | --------------------- |
| parking_db | parking_user | `PARKING_DB_PASSWORD` |
| psp_db     | psp_user     | `PSP_DB_PASSWORD`     |
| bank_db    | bank_user    | `BANK_DB_PASSWORD`    |

- Sa računara (aplikacija, DBeaver i sl.): `localhost:5434`
- Iz pgAdmin-a: host `postgres`, port `5432`, korisnik `postgres` (`POSTGRES_PASSWORD`)

psql u kontejneru:

```cmd
docker exec -it sep-postgres psql -U parking_user -d parking_db
docker exec -it sep-postgres psql -U psp_user -d psp_db
docker exec -it sep-postgres psql -U bank_user -d bank_db
```




Prvi put (iz foldera `backend`, u cmd-u), connection stringovi iz `.env`:

```cmd
for /f "tokens=1,* delims==" %a in ('findstr /b "PARKING_DB_PASSWORD=" ..\.env') do dotnet user-secrets set "ConnectionStrings:Default" "Host=localhost;Port=5434;Database=parking_db;Username=parking_user;Password=%b" --project src/Parking.Api
for /f "tokens=1,* delims==" %a in ('findstr /b "PSP_DB_PASSWORD=" ..\.env') do dotnet user-secrets set "ConnectionStrings:Default" "Host=localhost;Port=5434;Database=psp_db;Username=psp_user;Password=%b" --project src/Psp.Api
for /f "tokens=1,* delims==" %a in ('findstr /b "BANK_DB_PASSWORD=" ..\.env') do dotnet user-secrets set "ConnectionStrings:Default" "Host=localhost;Port=5434;Database=bank_db;Username=bank_user;Password=%b" --project src/Bank.Api
```

