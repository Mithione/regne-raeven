# Regneræven på Azure

Hjemmeside-udgaven (`src/Regneraeven.Server`) er den samme app som Windows-programmet, plus:

- **Familier uden e-mail.** En familie har en *familiekode* (fx `K7M3-Q2PD`). Forældre logger ind med familiekode, navn, adgangskode **og en kode fra en authenticator-app**. Børn trykker på deres navn og deres **billedkode** (fire billeder i rækkefølge) – men kun på enheder, en forælder har **godkendt**.
- **Én SQLite-fil** i containeren, som [Litestream](https://litestream.io) løbende kopierer til **Azure Blob Storage**.
- **Invitationskode** (valgfri), så kun inviterede familier kan oprette sig.

## Det billigste setup (ca. 0 kr./md.)

| Del | Valg | Pris |
|---|---|---|
| Hosting | Azure Container Apps, Consumption, skalerer til 0, 0,25 vCPU / 0,5 GiB, højst 1 kopi | 0 kr. inden for den månedlige gratiskvote (180.000 vCPU-sek, 360.000 GiB-sek, 2 mio. forespørgsler) |
| Data | SQLite i containeren + Litestream → Blob Storage (LRS, Hot) | Få øre – nogle MB og få skrivninger, kun mens nogen bruger siden |
| Login til Blob Storage | Managed identity (ingen nøgler – nøgle-adgang er slået fra) | 0 kr. |
| Container-image | GitHub Container Registry (bygges af GitHub Actions) | 0 kr. (container-lager og -trafik er gratis indtil videre) |
| Logning | Ingen Log Analytics | 0 kr. |
| Budget-alarm | E-mail ved 80 % af budgettet og hvis prognosen går over 100 % | 0 kr. |

Når ingen bruger siden, kører der intet. Den første side efter en pause tager nogle sekunder (containeren starter og henter databasen fra Blob Storage).

> **Børns data:** Vælg en region i EU (fx `swedencentral` eller `northeurope`). Skal andre familier bruge siden, bør der også være en kort privatlivspolitik. Vi gemmer kun fornavne/kælenavne – ingen e-mail, intet telefonnummer.

## Sådan logger man ind

Alle logger ind med to ting: noget de *ved* og noget de *har*.

| Hvem | Ved | Har | Session |
|---|---|---|---|
| **Voksen** | Familiekode, navn og adgangskode (mindst 10 tegn) | Telefon med authenticator-app (6-cifret kode). Mistet telefon: en af 10 gendannelseskoder | 2 timer uden brug, og væk når browseren lukkes |
| **Barn** | Billedkode (4 af 16 billeder) | En enhed, som en voksen har godkendt | 30 dage på enheden |

- **Ny familie:** *Opret familie* (`/konto/opret`) med invitationskoden → sæt authenticator-appen op (QR-kode) → gem gendannelseskoderne → opret børnene under **👪 Familie**.
- **Anden voksen:** Den første laver en engangskode under **👪 Familie** (gyldig 24 timer). Den anden bruger den på `/konto/deltag` og sætter sin egen app op.
- **Godkend en enhed:** Log ind som voksen på enheden (fx børnenes iPad) → **👪 Familie** → *Godkend denne enhed*. Login-siden viser derefter familiens børn, og de logger ind ved at trykke på deres navn og billedkode. Enheder kan fjernes igen, og så bliver børn på den logget ud inden for få minutter.
- **Forældre-tilstand:** På barnets skærm trykker en voksen **👪 For voksne**. Barnet logges ud, og den voksne logger ind med adgangskode og app-kode.
- Et barns login virker kun sammen med enhedens cookie. Et stjålet login-cookie kan ikke bruges på en anden enhed.
- Efter 6 forkerte forsøg er login låst i 15 minutter. En forælder kan låse et barn op med det samme ved at give en ny billedkode. Højst 20 login-forsøg pr. 5 minutter fra samme IP-adresse.
- Et barn ser kun sin egen profil. Kun voksne kan oprette/slette børn, ændre klasse, godkende enheder og skrive rigtige belønninger.
- **Glemt noget:** Et barn får en ny billedkode af en forælder. En voksen, der har mistet telefonen, logger ind med en gendannelseskode og vælger *Ny telefon / app*. En voksen, der har glemt adgangskoden eller mistet både telefon og koder, kan i dag kun hjælpes af en anden voksen i familien (admin-nulstilling kommer senere).

## Første gang

**1. Byg containeren.** Push til `main` – GitHub Actions (`.github/workflows/ci.yml`) tester koden og lægger billedet på `ghcr.io/mithione/regne-raeven:latest`.

**2. Lav et token, så Azure kan hente billedet.** Billedet er privat (ligesom repoet). Opret et *classic personal access token* på GitHub med kun `read:packages`.

**3. Opret alt i Azure** (kræver [Azure CLI](https://learn.microsoft.com/cli/azure/install-azure-cli)):

```powershell
az login
az group create --name rg-regneraeven --location swedencentral
az deployment group create --resource-group rg-regneraeven --template-file infra/main.bicep `
  --parameters image=ghcr.io/mithione/regne-raeven:latest registryUsername=Mithione `
               registryPassword=<GITHUB-TOKEN> inviteCode=<KODE> budgetEmail=<DIN-EMAIL> budgetAmount=25
```

Kommandoen skriver adressen (`url`) til sidst. Åbn den, opret familien med invitationskoden, sæt authenticator-appen op, opret børnene under **👪 Familie**, og godkend den enhed, børnene skal bruge. Tabellerne oprettes automatisk ved første start.

> Rettigheden til Blob Storage kan være op til 10 minutter om at slå igennem. Indtil da genstarter containeren et par gange – det er forventet.

**4. (Valgfrit) Eget domæne**, fx `regneraeven.dk`: Container Apps → *Custom domains* → tilføj domænet og et gratis administreret certifikat.

## Opdatere

Push til `main` → GitHub Actions bygger et nyt billede. Hent det i Azure:

```powershell
az containerapp update --name regneraeven --resource-group rg-regneraeven --image ghcr.io/mithione/regne-raeven:<commit-sha>
```

**Opdatér helst, når ingen bruger siden.** Under en opdatering kører den gamle og den nye version et øjeblik samtidig, og ændringer i den gamle i netop det øjeblik kan gå tabt.

## Data og backup

- Databasen er `/data/regneraeven.db` i containeren. Litestream (`src/Regneraeven.Server/litestream.yml`) kopierer ændringer til containeren `litestream` i storage-kontoen inden for ca. 5 sekunder og tager en fuld kopi en gang i døgnet. Der gemmes en uges historik, og slettede filer kan hentes tilbage i 7 dage (soft delete).
- Når en ny container starter, henter Litestream databasen fra Blob Storage, før hjemmesiden starter.
- **Der må kun køre én kopi** (`maxReplicas: 1`, `activeRevisionsMode: Single`). Skru ikke op for antallet.
- **Hente en kopi ned** (fx til at kigge i den eller gendanne et tidspunkt): giv dig selv rollen *Storage Blob Data Reader* på storage-kontoen, installér Litestream, og kør:

```powershell
az login
litestream restore -o regneraeven.db abs://<STORAGE-KONTO>@litestream/regneraeven
# Et bestemt tidspunkt: tilføj fx -timestamp 2026-12-01T18:00:00Z
```

## Køre hjemmeside-udgaven lokalt

```powershell
dotnet run --project src/Regneraeven.Server --launch-profile local
```

Åbn http://localhost:5188 – invitationskoden lokalt er `raev`. Databasen ligger i `src/Regneraeven.Server/App_Data/` (ikke med i git). Lokalt kører Litestream ikke.

Tests af login og familier: `dotnet test tests/Regneraeven.Server.Tests`.

## Databaseændringer

App-data (profiler, opgaver, XP …) har ét sæt SQLite-migreringer, som både Windows-programmet og hjemmesiden bruger:

```powershell
dotnet ef migrations add <Navn> -p src/Regneraeven.Web -s src/Regneraeven.Desktop -o Data/Migrations
```

Familier og logins (kun hjemmesiden) har deres egne:

```powershell
dotnet ef migrations add <Navn> -p src/Regneraeven.Server -s src/Regneraeven.Server --context AuthDb -o Data/Auth
```

## Senere forbedringer

- **Passkeys** for voksne som alternativ til authenticator-appen (understøttet i .NET 10).
- **Admin med Microsoft Entra ID:** et `/admin`-område (kun for administratorer) til invitationskoder, nulstilling og sletning.
- Automatisk udrulning fra GitHub Actions til Azure (OIDC), så `az containerapp update` ikke skal køres i hånden.
