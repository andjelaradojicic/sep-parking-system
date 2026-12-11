# Simulirana banka — demo računi i kartice

Iz foldera `backend` podesi lokalni `Bank:CardHashKey` jednom i pokreni Bank API u Development okruženju. Sačuvaj postojeći ključ ako je već podešen: promena ključa učiniće ranije upisane heševe neupotrebljivim.

```powershell
$bytes = New-Object byte[] 32
$rng = [System.Security.Cryptography.RandomNumberGenerator]::Create()
try { $rng.GetBytes($bytes) } finally { $rng.Dispose() }
@{ 'Bank:CardHashKey' = [Convert]::ToBase64String($bytes) } |
  ConvertTo-Json -Compress | dotnet user-secrets set --project src/Bank.Api | Out-Null
dotnet run --project src/Bank.Api --launch-profile https
```

U Development okruženju API primenjuje migracije i dodaje demo podatke ako nedostaju. Ponovno pokretanje ne dodaje duplikate niti vraća stanje računa na početnu vrednost. Svi podaci ispod su sintetički i namenjeni isključivo ovoj lokalnoj simulaciji.

## Računi

| Vlasnik | Broj računa | Početno stanje |
|---|---|---:|
| Parking Novi Sad (`ACQ-MRC-0001`) | `999000000000000151` | 0 RSD |
| Demo Kupac Jedan | `999000000000000248` | 25.000 RSD |
| Demo Kupac Dva | `999000000000000345` | 15.000 RSD |
| Demo Kupac Tri | `999000000000000442` | 5 RSD |

Broj trgovca `ACQ-MRC-0001` služi kartičnoj integraciji. PSP seed na `origin/main` trenutno koristi drugi broj računa primaoca. Pri QR integraciji treba ga uskladiti sa demo računom prodavca iz tabele. Mobilne korisnike ova celina ne kreira.

## Kartice

| Šema | Sintetički PAN | CVV | Istek | Ime na kartici |
|---|---|---|---|---|
| Visa | `4111111111111111` | `123` | `12/35` | Demo Kupac Jedan |
| Mastercard | `5555555555554444` | `234` | `12/35` | Demo Kupac Dva |
| DinaCard | `9891000000000003` | `345` | `12/35` | Demo Kupac Dva |
| Visa, nedovoljno za iznos veći od 5 RSD | `4000000000000002` | `456` | `12/35` | Demo Kupac Tri |

Baza čuva HMAC heševe i poslednje četiri cifre PAN-a, ne pune brojeve ni CVV. Autorizacija i forma nisu deo Celine 7.
