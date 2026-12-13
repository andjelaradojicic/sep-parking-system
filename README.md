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

Za Bank API kopirati `backend/src/Bank.Api/.env.example` u `backend/src/Bank.Api/.env` (`Bank__HmacSecret` isti kao u PSP-u, `Jwt__SigningKey`, `Seed__MobilePassword` za demo korisnike mobilne banke) i jednom podesiti lokalni `Bank:CardHashKey` prema [uputstvu za banku](backend/src/Bank.Api/README.md). Za Parking API podesiti `Jwt:SigningKey` prema [uputstvu za Parking](frontend/parking-web/README.md#registracija-i-prijava-kt1).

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
for %p in (parking-web psp-web bank-web buyer-bank-mobile) do npm ci --prefix %p
```

```cmd
for %p in (parking-web psp-web bank-web buyer-bank-mobile) do start "%p" cmd /k "cd %p && npx ng serve"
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
| buyer-bank-mobile | https://localhost:8100 |                 |
| Bank.Api, profil `lan` (telefon) | https://&lt;IP računara&gt;:7443 | |
| pgAdmin     |                        | http://localhost:5050 |

### Provera pokretanja

- Otvoriti `https://localhost:7001/api/health`, `https://localhost:7002/api/health` i `https://localhost:7003/api/health`. Svaki endpoint treba da vrati `"database": true`.
- `https://localhost:4201/zones` prikazuje parking zone, a `https://localhost:4203` prikazuje odgovor Bank API-ja. PSP više nema health ekran: `https://localhost:4202/admin/login` prikazuje formu za prijavu, a stanje baze proverava se na PSP API-ju.

### Mobilna aplikacija na telefonu (`buyer-bank-mobile`)

U pregledaču radi kao ostali frontend-i (`https://localhost:8100`). Za Android telefon u istoj Wi-Fi mreži:

1. Preduslovi: Android Studio sa Gradle JDK 21 (Settings → Build Tools → Gradle → Gradle JDK). Telefon mora imati Android 8.0 ili noviji.
2. Sertifikat za IP računara (`ipconfig` → Wi-Fi IPv4), jednom, iz foldera `frontend/.cert` u Git Bash-u (zameniti `192.168.1.13`):

   ```bash
   MSYS_NO_PATHCONV=1 openssl req -x509 -newkey rsa:2048 -nodes -keyout lan-ca.key -out lan-ca.pem -days 730 -subj "/CN=SEP Dev LAN CA" -addext "basicConstraints=critical,CA:TRUE" -addext "keyUsage=critical,keyCertSign,cRLSign"
   MSYS_NO_PATHCONV=1 openssl req -newkey rsa:2048 -nodes -keyout lan.key -out lan.csr -subj "/CN=192.168.1.13"
   printf "subjectAltName=IP:192.168.1.13,DNS:localhost\nbasicConstraints=CA:FALSE\nkeyUsage=critical,digitalSignature,keyEncipherment\nextendedKeyUsage=serverAuth\n" > lan.ext
   openssl x509 -req -in lan.csr -CA lan-ca.pem -CAkey lan-ca.key -CAcreateserial -out lan.pem -days 397 -extfile lan.ext
   openssl x509 -in lan-ca.pem -outform der -out lan-ca.crt
   ```

3. Na telefonu instalirati `lan-ca.crt`: Settings → Security → Encryption & credentials → Install a certificate → CA certificate. Samo debug build aplikacije veruje ovom CA.
4. Bank API pokrenuti sa profilom `lan` (sluša i na `https://localhost:7003` i na `https://0.0.0.0:7443`) i u Windows Firewall-u dozvoliti port 7443. Provera sa telefona: `https://<IP>:7443/api/health`.

   ```cmd
   dotnet run --project src\Bank.Api --launch-profile lan
   ```

5. Upisati IP u `frontend/buyer-bank-mobile/src/environments/environment.lan.ts`, pa iz foldera `frontend/buyer-bank-mobile`:

   ```cmd
   npx ng build --configuration production,lan && npx cap sync android && npx cap open android
   ```

6. U Android Studio-u povezati telefon (USB debugging) i pokrenuti **Run**. Demo korisnici: `kupac1`, `kupac2`, `kupac3`, lozinka iz `Seed__MobilePassword`.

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

