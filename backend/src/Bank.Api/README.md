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

Kartični tok koristi ID trgovca `ACQ-MRC-0001`. QR uplata koristi broj računa primaoca; PSP seed postavlja trgovca Parking Novi Sad na demo račun prodavca iz tabele.

## Mobilna banka

Bank API pri pokretanju traži i ova dva ključa u lokalnom `.env` (vrednosti su lokalne, ne idu u repo):

```
Jwt__SigningKey=<dugačka nasumična vrednost>
Seed__MobilePassword=<lozinka za demo mobilne korisnike>
```

U Development okruženju API kreira tri mobilna korisnika, svakog sa lozinkom iz `Seed__MobilePassword`:

| Korisničko ime | Račun |
|---|---|
| `kupac1` | Demo Kupac Jedan, `999000000000000248` |
| `kupac2` | Demo Kupac Dva, `999000000000000345` |
| `kupac3` | Demo Kupac Tri, `999000000000000442` |

`POST /api/mobile/auth/login` vraća JWT; `GET /api/mobile/accounts/me` sa tim tokenom vraća račun i stanje prijavljenog korisnika. U Scalar-u token unesi u polje Bearer.

## Kartice

| Šema | Sintetički PAN | CVV | Istek | Ime na kartici |
|---|---|---|---|---|
| Visa | `4111111111111111` | `123` | `12/35` | Demo Kupac Jedan |
| Mastercard | `5555555555554444` | `234` | `12/35` | Demo Kupac Dva |
| DinaCard | `9891000000000003` | `345` | `12/35` | Demo Kupac Dva |
| Visa, nedovoljno za iznos veći od 5 RSD | `4000000000000002` | `456` | `12/35` | Demo Kupac Tri |

Baza čuva HMAC heševe i poslednje četiri cifre PAN-a, ne pune brojeve ni CVV.

## Payment request i kartična forma

Pokreni Bank API, `bank-web`, PSP API i `psp-web` u Development okruženju. Lokalni
`Bank:PaymentFormBaseUrl` je `https://localhost:4203/pay/`, a
`Bank:PspReturnUrlPrefix` je `https://localhost:4202/checkout/`.
Postavi `Bank__HmacSecret` u lokalni `.env`, sa istom vrednošću kao u PSP-u.

Na PSP checkout-u demo trgovca Parking Novi Sad izaberi **Platna kartica**. PSP u pozadini šalje potpisani zahtev za `ACQ-MRC-0001` i preusmerava na vraćeni `paymentUrl`.
Ponovljen zahtev sa istim trgovcem, STAN-om, timestamp-om i podacima vraća isti link, bez produženja roka.
Klik na **Plati** pokreće proveru formata i autorizaciju u simuliranoj banci.
Neispravan format ne troši pokušaj. Ispravno formatiran zahtev ima samo jedan
pokušaj, bez obzira na ishod. Za odobren zahtev banka rezerviše iznos u RSD
i beleži rezervaciju u `account_movements`. Lokalna forma ne šalje iznos.

Posle odluke forma vraća kupca na PSP checkout rezultat. Bank API koristi
`Psp:BaseUrl` i `Bank__HmacSecret` za dostavu potpisanog ishoda. Pri mrežnoj
grešci ili privremenom HTTP odgovoru dostava se ponavlja iz podataka u bazi,
najviše pet puta nakon prvog pokušaja. PAN i CVV nisu deo notifikacije.

Ponovljiv smoke test: iz foldera `backend`, uz pokrenut lokalni Bank API, izvrši
sledeće u PowerShell-u. Test kreira tri demo payment request-a; preporučena je
izdvojena test baza. Ne šalje kartične podatke.

```powershell
$entry = Get-Content src/Bank.Api/.env |
    Where-Object { $_ -match '^\s*Bank__HmacSecret\s*=' } |
    Select-Object -First 1
if (-not $entry) { throw 'Bank__HmacSecret nije podešen.' }
$env:BANK_SMOKE_HMAC_SECRET = ($entry -split '=', 2)[1].Trim().Trim('"').Trim("'")
try { node --use-system-ca src/Bank.Api/smoke/payment-requests.mjs }
finally { Remove-Item Env:BANK_SMOKE_HMAC_SECRET }
```

Ako Bank API sluša na drugom lokalnom HTTPS portu, postavi i `BANK_SMOKE_ORIGIN`.
