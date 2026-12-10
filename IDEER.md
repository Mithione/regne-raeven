# Ideer til Regneræven 🦊

Her samler vi ideer. Skriv dem ind under **Nye ideer**, og flyt dem videre, når de bliver besluttet eller lavet.

## Nye ideer

- **Mere til værelset:** flere temaer, ting og dyr, sæsonting (jul, halloween), små pyntegenstande der kan stilles på hylder og borde, flere af samme ting, vise sit værelse til søskende-profilerne.
- **Mere 10-finger:** en daglig skriveopgave ved siden af dagens regneopgaver, egne titler/unlocks for skrivning (fx »Lynpote«), to tegnede hænder der viser fingeren.

## Planlagt

- **Domæne:** tjek om `regneraeven.dk` er ledigt (punktum.dk).
- **Apple-apps til iPhone og iPad:** Regneræven skal bygges som app til Apple – én app med support til både iPhone og iPad. Skærmbillederne skal passe til begge størrelser (iPhone på højkant, iPad på både højkant og tværs), og regnemotoren, opgaverne og XP fra `Regneraeven.Core` genbruges. Udgives via App Store.

## Mulige forbedringer

- Flere opgavetyper: cirklens omkreds og areal, gennemsnit, rumfang, diagrammer og aflæsning.
- Tekststykker i spillet, ikke kun regnestykker.
- Badges ud over titlerne, fx »10 brøker i træk« eller »7 dage i træk«.
- Statistik for forældre: hvilke emner barnet har svært ved.
- Tabel-quiz på tid i Tabeller.
- Mørkt tema.
- Lyd og animation ved rigtige svar, som man kan slå fra.
- Billede af opgaven fra bogen gemt sammen med en gemt opgave.

## Lavet

- **Gratis temaer, XP for 10-finger og opgavesæt** (10. dec. 2026): alle værelsets temaer kan vælges frit – kun ting og dyr koster guld, og børn der havde købt et tema, har fået guldet tilbage. Hver 10-finger-lektion med stjerner giver nu XP (2 pr. stjerne, de første 10 om dagen) oven i XP for nye stjerner. Voksne kan lave »🎯 Opgavesæt« med tabeller, 10-finger-lektioner og opgaver i et emne og give bonusguld, når det hele er klaret.

- **XP, bonusguld og 🎤 i »Øv en tabel«** (9. dec. 2026): hver færdig tabel giver 5 XP (de første 10 om dagen); 3 tabeller i træk giver 5 guld i bonus og 5 i træk 10 guld (én gang om dagen; over 10 minutters pause starter forfra). Svarene kan siges højt: browserens talegenkendelse på hjemmesiden, Windows' stemmeskrivning i programmet. Både »syv, fjorten …« og »en gange syv er syv« forstås.

- **Mit værelse med temaer og kæledyr** (9. dec. 2026, prototype 4): 5 temaer med hver deres ræv, ca. 55 ting, hund, kat, kanin og akvarium, der går rundt, spiser og sover; ting på væggen kan flyttes – også til sidevæggen – uden at overlappe; lyd, der kan slås fra. Det gamle værelse er erstattet, og alle børn har fået guldet tilbage for deres gamle ting.

- **Første udrulning til Azure** (30. nov. 2026): hjemmesiden kører på Azure Container Apps i et delt miljø (kun ét pr. region pr. abonnement), ca. 0 kr./md.

- **Adgangsnøgler og side om privatliv** (30. nov. 2026): voksne kan logge ind med en adgangsnøgle (passkey) i stedet for adgangskode + kode fra appen; ny side `/privatliv` om hvad der gemmes, hvor, hvor længe, cookies og rettigheder.

- **Automatisk udrulning fra GitHub Actions** (30. nov. 2026): push til `main` bygger containeren, udruller den til Azure med OIDC (ingen Azure-hemmeligheder i GitHub) og tjekker `/healthz`.

- **Admin-del med Microsoft Entra ID** (30. nov. 2026): `/admin` med invitationskoder (14 dage), nulstillingskoder (24 timer) til voksne, der har glemt adgangskoden eller mistet telefonen, overblik uden børnenes navne og sletning af familier. Erstatter »Glemt adgangskode« via e-mail – familierne har ingen e-mail.

- **To-faktor-login** (30. nov. 2026): voksne med adgangskode + authenticator-app og gendannelseskoder; børn kun på enheder, en voksen har godkendt; »For voksne« kræver fuldt voksen-login.

- **Familier, billedkoder og SQLite + Litestream** (30. nov. 2026): familier uden e-mail (familiekode, voksne med adgangskode, børn med billedkode af 4 billeder), siden »Familie«; hjemmesiden bruger én SQLite-fil, som Litestream kopierer til Azure Blob Storage med managed identity. Azure SQL er fjernet.

- **Opgraderet til .NET 10** (30. nov. 2026): alle projekter, NuGet-pakker, dotnet-ef, Dockerfile og GitHub Actions flyttet fra .NET 8 (som ikke længere får sikkerhedsopdateringer) til .NET 10 LTS.

- **Hyggeligere værelse med flyt, vend, drej og lag** (23. nov. 2026): tegninger i legende »klistermærke«-stil med tykke konturer, gardiner, nat/dag, blinkende ræv; alle ting og ræven kan trækkes frit, vendes, drejes og lægges frem/tilbage; kassen til ting man ikke bruger; gamle værelser konverteres automatisk.

- **Guld og mit ræve-værelse** (23. nov. 2026): guld følger med XP (1 pr. 4 XP, også 10-finger og bonusser), butik med ca. 40 tegnede ting i 9 kategorier, værelse med barnets ræv, level-låste ting, startguld til eksisterende børn.

- **Hjemmeside-udgave forberedt til Azure** (23. nov. 2026): server-projekt med forælder-login og Azure SQL, Dockerfile, GitHub Actions og Bicep-skabelon.
- **GitHub** (23. nov. 2026): privat repo Mithione/regne-raeven.

- **Læs regnereglerne højt** (23. nov. 2026): 🔊-knapper på reglerne, matematik læses som ord, kvinde-/mandestemme og tempo under profilen (kun dansk kvindestemme på computeren i dag).

- **Bonus for dage i træk** (23. nov. 2026): milepæle ved 3, 7, 14, 30, 50 og 100 dage med XP-bonus og selvvalgt eksklusiv belønning, fridage (én pr. 7 dage, højst 2), rigtige belønninger fra forældre, flamme-kort på forsiden.

- **Lektier med dato** (23. nov. 2026): flueben + afleveringsdato, »Lektier der skal laves« på forsiden med forsinkede markeret, filter »Lektier« sorteret efter dato.

- **Lær 10-finger-systemet** (23. nov. 2026): 18 lektioner på et tegnet dansk tastatur med fingerfarver, præcision og ord/min, 1–3 stjerner og XP pr. ny stjerne, lektion med regnestykker.

- **Flere slags unlocks** (23. nov. 2026): rammer om avataren, baggrunde og farvetemaer under »Mine unlocks«, låst op mellem titel-levels. Kun ræve som avatar – startdyrene er fjernet.

- **Rævetitler og unlocks under profilen** (23. nov. 2026): titler flyttet til »Din profil«, 11 tegnede ræve låses op ved titel-levels, gråtonede låste ræve, »Brug den nu« i level-up-dialogen.

- **Indtal opgaver med mikrofonen** (23. nov. 2026): 🎤-knap under »Gem en opgave«, der starter Windows' stemmeskrivning (dansk). Talte regnestykker oversættes til tal og tegn med et »Brug det«-forslag. Browserens talegenkendelse bruges, hvis det bliver en hjemmeside.

- Første version: regneregler, trin for trin, tabeller, gemte opgaver med tags, låst lommeregner, regnespil med XP og rævetitler (23. nov. 2026).
