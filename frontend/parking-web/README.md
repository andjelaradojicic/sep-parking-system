# ParkingWeb

This project was generated using [Angular CLI](https://github.com/angular/angular-cli) version 21.2.30.

## Development server

To start a local development server, run:

```bash
ng serve
```

Once the server is running, open `https://localhost:4201/`. The application will automatically reload whenever you modify any of the source files.

## Code scaffolding

Angular CLI includes powerful code scaffolding tools. To generate a new component, run:

```bash
ng generate component component-name
```

For a complete list of available schematics (such as `components`, `directives`, or `pipes`), run:

```bash
ng generate --help
```

## Building

To build the project run:

```bash
ng build
```

This will compile your project and store the build artifacts in the `dist/` directory. By default, the production build optimizes your application for performance and speed.

## Running unit tests

To execute unit tests with the [Vitest](https://vitest.dev/) test runner, use the following command:

```bash
ng test
```

## Running end-to-end tests

For end-to-end (e2e) testing, run:

```bash
ng e2e
```

Angular CLI does not come with an end-to-end testing framework by default. You can choose one that suits your needs.

## Additional Resources

For more information on using the Angular CLI, including detailed command references, visit the [Angular CLI Overview and Command Reference](https://angular.dev/tools/cli) page.
## Registracija i prijava (KT1)

Iz foldera `backend` postavi lokalni ključ (jednom) i pokreni Parking API.
Postojeći ključ ne treba menjati. Komande su za PowerShell:

```powershell
$bytes = New-Object byte[] 32
$random = [System.Security.Cryptography.RandomNumberGenerator]::Create()
$random.GetBytes($bytes)
$random.Dispose()
dotnet user-secrets set "Jwt:SigningKey" ([Convert]::ToBase64String($bytes)) --project src/Parking.Api
dotnet run --project src/Parking.Api --launch-profile https
```

Pokreni Angular iz foldera `frontend/parking-web` sa `npm start` i otvori
`https://localhost:4201/register`. Napravi nalog, prijavi se i proveri da je
`/sessions` dostupan. Posle odjave direktan odlazak na `/sessions` vodi na prijavu.
Na `/zones` se bez prijave vide aktivne zone i pravila, a na `/vehicles`
prijavljeni korisnik upravlja svojim vozilima.
Na `/sessions` su aktivne sesije sa odbrojavanjem, a na `/history` nalozi i plaćanja od najnovijeg. Posle povratka sa PSP-a rezultat se učitava sa Parking API-ja. PSP status prikazuje se odvojeno i sam ne aktivira sesiju.

## Parking nalog i PSP checkout

Pokreni i PSP API i PSP web. Za lokalnog seed trgovca `MRC-PARKING-01`,
postavi sledeće vrednosti iz foldera `backend` (ne commit-uj ključ):

```powershell
dotnet user-secrets set "Psp:MerchantId" "MRC-PARKING-01" --project src/Parking.Api
dotnet user-secrets set "Psp:ApiKey" "<API ključ parking trgovca>" --project src/Parking.Api
```

Vrednost za seed trgovca je `Seed__ParkingApiKey` iz konfiguracije PSP-a.
Lokalni launch profili postavljaju `Psp__BaseUrl=https://localhost:7002`.
Ako pokrećeš Parking API bez launch profila, postavi `Psp__BaseUrl` u okruženju procesa.

Na `/purchase` izaberi zonu, vozilo i trajanje, izračunaj cenu i klikni
**Idi na plaćanje**. Ako PSP nije dostupan, ponovi klik sa istim izborom.
Preusmeravanje na checkout ne aktivira parking sesiju.
