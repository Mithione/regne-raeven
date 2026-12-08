# Regneræven på Azure

Hjemmeside-udgaven (`src/Regneraeven.Server`) er den samme app som Windows-programmet, plus:

- **Familier uden e-mail.** En familie har en *familiekode* (fx `K7M3-Q2PD`). Forældre logger ind med familiekode, navn, adgangskode **og en kode fra en authenticator-app**. Børn trykker på deres navn og deres **billedkode** (fire billeder i rækkefølge) – men kun på enheder, en forælder har **godkendt**.
- **Én SQLite-fil** i containeren, som [Litestream](https://litestream.io) løbende kopierer til **Azure Blob Storage**.
- **Kun inviterede familier:** engangs-invitationskoder fra admin-delen (eller en fast kode i indstillingerne).
- **Admin-del** (`/admin`) med log ind via **Microsoft Entra ID** – kun for brugere med app-rollen *Admin*.

## Det billigste setup (ca. 0 kr./md.)

| Del | Valg | Pris |
|---|---|---|
| Hosting | Azure Container Apps, Consumption, skalerer til 0, 0,25 vCPU / 0,5 GiB, højst 1 kopi | 0 kr. inden for den månedlige gratiskvote (180.000 vCPU-sek, 360.000 GiB-sek, 2 mio. forespørgsler) |
| Data | SQLite i containeren + Litestream → Blob Storage (LRS, Hot) | Få øre – nogle MB og få skrivninger, kun mens nogen bruger siden |
| Login til Blob Storage | Managed identity (ingen nøgler – nøgle-adgang er slået fra) | 0 kr. |
| Container-image | GitHub Container Registry (bygges af GitHub Actions) | 0 kr. (container-lager og -trafik er gratis indtil videre) |
| Logning | Ingen Log Analytics | 0 kr. |
| Budget-alarm | E-mail ved 80 % af budgettet og hvis prognosen går over 100 % | 0 kr. |
| Admin-login | Microsoft Entra ID (app-registrering i din egen tenant, ingen client secret) | 0 kr. |

Når ingen bruger siden, kører der intet. Den første side efter en pause tager nogle sekunder (containeren starter og henter databasen fra Blob Storage).

> **Børns data:** Vælg en region i EU (fx `swedencentral` eller `northeurope`). Skal andre familier bruge siden, bør der også være en kort privatlivspolitik. Vi gemmer kun fornavne/kælenavne – ingen e-mail, intet telefonnummer.

## Sådan logger man ind

Alle logger ind med to ting: noget de *ved* og noget de *har*.

| Hvem | Ved | Har | Session |
|---|---|---|---|
| **Voksen** | Familiekode, navn og adgangskode (mindst 10 tegn) | Telefon med authenticator-app (6-cifret kode). Mistet telefon: en af 10 gendannelseskoder. **Eller** en adgangsnøgle (passkey) i stedet for både adgangskode og kode | 2 timer uden brug, og væk når browseren lukkes |
| **Barn** | Billedkode (4 af 16 billeder) | En enhed, som en voksen har godkendt | 30 dage på enheden |

- **Ny familie:** *Opret familie* (`/konto/opret`) med en invitationskode fra admin-delen → sæt authenticator-appen op (QR-kode) → gem gendannelseskoderne → opret børnene under **👪 Familie**.
- **Adgangsnøgle (passkey):** En voksen, der er logget ind, kan under **👪 Familie** tilføje adgangsnøgler (højst 10), fx på sin telefon eller computer. Derefter er *🔑 Log ind med adgangsnøgle* nok – telefonen/computeren beder om fingeraftryk, ansigt eller PIN, så det tæller som begge faktorer. Kun den offentlige nøgle gemmes. Authenticator-appen skal stadig sættes op først, og den og gendannelseskoderne virker fortsat som reserve.
- **Anden voksen:** Den første laver en engangskode under **👪 Familie** (gyldig 24 timer). Den anden bruger den på `/konto/deltag` og sætter sin egen app op.
- **Godkend en enhed:** Log ind som voksen på enheden (fx børnenes iPad) → **👪 Familie** → *Godkend denne enhed*. Login-siden viser derefter familiens børn, og de logger ind ved at trykke på deres navn og billedkode. Enheder kan fjernes igen, og så bliver børn på den logget ud inden for få minutter.
- **Forældre-tilstand:** På barnets skærm trykker en voksen **👪 For voksne**. Barnet logges ud, og den voksne logger ind med adgangskode og app-kode.
- Et barns login virker kun sammen med enhedens cookie. Et stjålet login-cookie kan ikke bruges på en anden enhed.
- Efter 6 forkerte forsøg er login låst i 15 minutter. En forælder kan låse et barn op med det samme ved at give en ny billedkode. Højst 20 login-forsøg pr. 5 minutter fra samme IP-adresse.
- Et barn ser kun sin egen profil. Kun voksne kan oprette/slette børn, ændre klasse, godkende enheder og skrive rigtige belønninger.
- **Glemt noget:** Et barn får en ny billedkode af en forælder. En voksen, der har mistet telefonen, logger ind med en gendannelseskode og vælger *Ny telefon / app*. En voksen, der har glemt adgangskoden eller mistet både telefon og koder, får en **nulstillingskode** af administratoren og bruger den på `/konto/nulstil` (ny adgangskode, derefter ny authenticator-app). Nulstillingen sletter også den voksnes adgangsnøgler. En mistet telefon med en adgangsnøgle fjernes under **👪 Familie** (*Fjern*).

## Første gang

**1. Byg containeren.** Push til `main` – GitHub Actions (`.github/workflows/ci.yml`) tester koden og lægger billedet på `ghcr.io/mithione/regne-raeven:latest`.

**2. Lav et token, så Azure kan hente billedet.** Billedet er privat (ligesom repoet). Opret et *classic personal access token* på GitHub med kun `read:packages`.

**3. Opret alt i Azure** (kræver [Azure CLI](https://learn.microsoft.com/cli/azure/install-azure-cli)):

```powershell
az login
az group create --name rg-regneraeven --location swedencentral
az deployment group create --resource-group rg-regneraeven --template-file infra/main.bicep `
  --parameters image=ghcr.io/mithione/regne-raeven:latest registryUsername=Mithione `
               registryPassword=<GITHUB-TOKEN> budgetEmail=<DIN-EMAIL> budgetAmount=25 `
               githubRepo=Mithione/regne-raeven githubSubjectPrefix=repo:Mithione@38582221/regne-raeven@1469081235 `
               privacyContact=<KONTAKT>
```

`githubSubjectPrefix` skal svare til det, GitHub skriver i sit OIDC-token. Repoet bruger »immutable subject« (ejer- og repo-id i stedet for kun navne), så Azure kun stoler på netop dette repo, også hvis navnet senere bliver genbrugt. Værdien står i `sub_claim_prefix` fra `gh api repos/Mithione/regne-raeven/actions/oidc/customization/sub`. Passer den ikke, fejler deploy-jobbet med `AADSTS700213: No matching federated identity record`.

Kommandoen skriver adressen (`url`) til sidst. Tabellerne oprettes automatisk ved første start.

`privacyContact` er den kontakt (fx en e-mailadresse), der står på siden **Privatliv og cookies** (`<url>/privatliv`). Familierne skal kunne skrive til dig for at få indsigt i eller slette deres data. Læs siden igennem, før andre familier end jeres egen begynder at bruge Regneræven: den beskriver, hvad der gemmes, hvor (vælg en region i EU, fx `swedencentral`), hvor længe, og hvilke cookies siden bruger. Ændrer du, hvad der gemmes, så ret også `src/Regneraeven.Server/Views/Privacy/Index.cshtml` og datoen i `PrivacyController`.

> **Kun ét Container Apps-miljø pr. region.** Har abonnementet allerede et miljø i regionen (fejlen `MaxNumberOfRegionalEnvironmentsInSubExceeded`), så kør i det eksisterende med `environmentId=<ID>` (find id'et med `az containerapp env list --query "[].id"`). Regneræven får stadig sin egen resource-gruppe, storage og identiteter. Bemærk: sender det miljø logs til Log Analytics, kommer Regnerævens logs også dertil (koster lidt).

> Rettigheden til Blob Storage kan være op til 10 minutter om at slå igennem. Indtil da genstarter containeren et par gange – det er forventet.

**4. Admin-delen (Entra ID).** Opret app-registreringen og giv dig selv rollen *Admin* (kræver PowerShell 7):

```powershell
./infra/admin-app.ps1 -AppUrl <URL-FRA-TRIN-3>
```

Scriptet skriver `adminTenantId` og `adminClientId`. Kør deployment-kommandoen fra trin 3 igen med dem tilføjet:

```powershell
  ... adminTenantId=<TENANT-ID> adminClientId=<CLIENT-ID>
```

Åbn `<url>/admin`, log ind med din Microsoft-konto, og lav en invitationskode til jer selv. Opret familien på `<url>/konto/opret`, sæt authenticator-appen op, opret børnene under **👪 Familie**, og godkend den enhed, børnene skal bruge.

- Kun log ind – Regneræven henter ikke noget fra Microsoft Graph, og der er ingen client secret, der skal fornyes.
- Kun brugere, der har fået rollen *Admin* på app-registreringen, kan logge ind. Flere administratorer: Entra ID → *Enterprise applications* → *Regneraeven admin* → *Users and groups*.
- Slå to-trins-login til for din Microsoft-konto (fx *Security defaults*), så admin-delen også er beskyttet af to faktorer.
- Admin-delen kræver https – også lokalt (`https://localhost:7188/admin`).
- Uden `adminTenantId`/`adminClientId` findes admin-delen ikke. Så kan familier kun oprettes med den faste kode i parameteren `inviteCode`.

**5. Automatisk udrulning fra GitHub.** Deployment-kommandoen skriver også `githubVariables` (fem værdier, ingen af dem hemmelige). Læg dem ind på GitHub under repoets *Settings → Secrets and variables → Actions → Variables*:

| Variabel | Værdi |
|---|---|
| `AZURE_CLIENT_ID` | fra `githubVariables` |
| `AZURE_TENANT_ID` | fra `githubVariables` |
| `AZURE_SUBSCRIPTION_ID` | fra `githubVariables` |
| `AZURE_RESOURCE_GROUP` | fra `githubVariables` (`rg-regneraeven`) |
| `AZURE_CONTAINERAPP` | fra `githubVariables` (`regneraeven`) |

Kan du ikke finde dem igen: `az deployment group show --resource-group rg-regneraeven --name main --query properties.outputs.githubVariables.value`.

**6. (Valgfrit) Eget domæne**, fx `regneraeven.dk`: Container Apps → *Custom domains* → tilføj domænet og et gratis administreret certifikat. Kør derefter `./infra/admin-app.ps1 -AppUrl https://regneraeven.dk`, så Entra ID kender den nye adresse.

## Opdatere

**Push til `main`** – så sker resten af sig selv (`.github/workflows/ci.yml`):

1. Tests kører, og containeren bygges og lægges på `ghcr.io/mithione/regne-raeven:<commit-sha>`.
2. Jobbet **deploy** logger ind i Azure med GitHubs OIDC-token og skifter Container App'en til det nye billede.
3. Det venter, til den nye version er klar og `/healthz` svarer. Ellers bliver jobbet rødt (den gamle version kører videre, hvis den nye ikke starter).

Sikkerhed: Der ligger ingen Azure-nøgler eller -adgangskoder i GitHub. Azure stoler kun på tokens fra pushes til `main` i dette repo, og deploy-identiteten (`regneraeven-deploy`) må kun ændre Container App'en og læse resource-gruppen. Pull requests kan ikke udrulle.

Indtil variablerne fra trin 5 er sat, springes deploy-jobbet over. Udrulning i hånden virker stadig:

```powershell
az containerapp update --name regneraeven --resource-group rg-regneraeven --image ghcr.io/mithione/regne-raeven:<commit-sha>
```

**Push helst, når ingen bruger siden.** Under en opdatering kører den gamle og den nye version et øjeblik samtidig, og ændringer i den gamle i netop det øjeblik kan gå tabt.

**Kører du `main.bicep` igen** (fx for at ændre en indstilling), så brug `image=ghcr.io/mithione/regne-raeven:latest` – det er altid det nyeste fra `main`.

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

Åbn https://localhost:7188 (eller http://localhost:5188) – invitationskoden lokalt er `raev`. Databasen ligger i `src/Regneraeven.Server/App_Data/` (ikke med i git). Lokalt kører Litestream ikke. Admin-delen lokalt: kør `infra/admin-app.ps1` (den tilføjer `https://localhost:7188` som adresse) og sæt `Admin__TenantId` og `Admin__ClientId` som miljøvariabler.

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

## Admin-delen

| Hvad | Hvordan |
|---|---|
| **Invitationer** | *Lav invitationskode* (med en note om, hvem den er til). Koden virker én gang i 14 dage og vises kun én gang. |
| **Nulstil en voksen** | Tryk *Nulstil* ved den voksne. Koden virker én gang i 24 timer – giv den til personen (fx på telefon). De vælger ny adgangskode på `/konto/nulstil` og sætter en ny authenticator-app op. Deres adgangsnøgler slettes. |
| **Slet en familie** | Skriv familiekoden for at bekræfte. Alt slettes: logins, enheder, profiler, opgaver og XP. |
| **Overblik** | Antal familier, voksne, børn og godkendte enheder, og hvornår familien sidst var aktiv. Børnenes navne vises ikke. |

Alle admin-handlinger skrives i loggen (`az containerapp logs show --name regneraeven --resource-group rg-regneraeven`).
