# Presence Microservice

## Projektoversigt

**Presence-Microservice** er en lille del af Bizcord-systemet, som holder styr på, om brugere er **online eller offline**.  
Den har et simpelt **REST API**, som andre systemer kan bruge til at:

- tilføje en brugers status
- opdatere status (f.eks. fra online til offline)
- hente en brugers nuværende status

Når en brugers status ændrer sig, sender mikroservicen en besked gennem **RabbitMQ**, så andre dele af systemet kan reagere på ændringen.  
På den måde kan systemet arbejde sammen uden at være tæt koblet – helt i tråd med principperne bag **microservice-arkitekturen**.

Der er også indbygget **Health Checks**, som bruges til at tjekke, om servicen og RabbitMQ-forbindelsen fungerer som de skal.

## Arkitektur & Teknologier

**Vores Presence-Microservice** er bygget som en del af et system, der består af flere små og uafhængige services. Hver service har sit eget ansvar, hvilket gør systemet nemmere at udvide og vedligeholde.

Vores service er lavet med **.NET 8** og kommunikerer gennem et **REST API** og **RabbitMQ**.

RabbitMQ bruges til at sende beskeder, når en brugers status ændrer sig, så andre dele af systemet kan reagere automatisk – uden at være direkte forbundet.

### 🔧 Teknologier brugt

- **.NET 8 / ASP.NET Core** – til at bygge selve API’et
- **RabbitMQ** – til at sende beskeder mellem services
- **Docker & Docker Compose** – til at køre hele miljøet
- **xUnit & FluentAssertions** – til test af funktioner og integration
- **Health Checks** – til at sikre, at servicen og RabbitMQ kører som de skal

Arkitekturen gør, at **Presence-Microservice** kan køre for sig selv, men stadig arbejde sammen med de andre services gennem RabbitMQ.

## Projektstruktur

Projektet er delt op i mapper for at holde koden overskuelig og adskille de forskellige dele af systemet.

```bash
presence-microservice/
├── src/
│   ├── Presence.Api/
│   │   ├── Controllers/                # Indeholder API-endpoints (fx /presence og /health)
│   │   ├── Messaging/                  # Håndterer beskeder via RabbitMQ
│   │   ├── Models/                     # Indeholder datamodeller (fx PresenceStatus)
│   │   ├── Program.cs                  # Starter hele applikationen
│   │   ├── appsettings.json            # Indeholder konfigurationer (fx RabbitMQ, porte m.m.)
│   │   └── Presence.Api.csproj         # Projektfil for API’et
│   │
│   └── PresenceMicroservice.Shared/
│       ├── Models/                     # Delte klasser som bruges på tværs af projekter
│       └── PresenceMicroservice.Shared.csproj
│
├── tests/
│   ├── Presence.Api.UnitTests/         # Tester små funktioner (fx RabbitMqConfig)
│   └── Presence.Api.IntegrationTests/  # Tester hvordan systemet virker samlet
│
├── Dockerfile                          # Fortæller hvordan servicen skal bygges i Docker
├── docker-compose.yml                  # Starter både Presence API og RabbitMQ samtidig
└── README.md                           # Dokumentation for hele servicen
```

### Forklaring af arkitektur og opdeling

- **Domain (kerneforretning)**  
  Indeholder logikken og modellerne (fx `Presence`, `UserId`) uden afhængigheder til RabbitMQ eller HTTP.  
  Det gør koden nem at teste og ændre uden at påvirke resten af systemet.

- **Infrastructure (teknisk lag)**  
  Her ligger implementeringer som fx `InMemoryUserPresenceRepository`.  
  Domain-laget bruger kun interfaces, så jeg kan skifte database eller beskedsystem uden at ændre logikken.

- **Messaging (RabbitMQ-kommunikation)**  
  Styrer alt omkring beskeder.  
  `IMessageClient` definerer interfacet, og `RabbitMqMessageClient` står for selve forbindelsen.  
  Det gør systemet fleksibelt og løst koblet.

- **Services (applikationslaget)**  
  `PresenceService` håndterer al forretningslogik, som at validere data, opdatere status og sende events.  
  Det holder API’et simpelt og rent.

- **Shared (fælles modeller)**  
  Indeholder DTO’er som `PresenceDto` og `PresenceUpsertRequest`, der bruges til kommunikation mellem services.

- **Minimal APIs i `Program.cs`**  
  Her defineres endpoints direkte, hvilket giver en let og overskuelig struktur uden controllere.

- **Tests**  
  Unit tests tester mindre dele af koden, mens integrationstests sikrer, at API’et fungerer som helhed.

- **Docker & Compose**  
  Bruges til at køre API’et og RabbitMQ samlet.  
  Healthchecks sørger for, at alt starter i den rigtige rækkefølge.

## Feature

Presence-featuret er kernen i servicen og sørger for at holde styr på, om brugere er online eller offline i realtid.

Den fungerer som et centralt bindeled mellem Bizcords forskellige dele — fx chat, møder og notifikationer — og sikrer, at de altid har opdateret information om brugernes tilstedeværelse.

Når en brugers status ændrer sig, sender servicen et event via RabbitMQ, som de andre mikroservices automatisk kan reagere på.
Dette gør hele systemet mere dynamisk og levende, uden at de enkelte dele er tæt forbundet.

### Hvorfor denne tilgang fungerer godt

- **_Realtid og skalerbarhed:_** Brugernes status opdateres løbende gennem heartbeats, så systemet altid viser det korrekte billede.
- **_Løs kobling via RabbitMQ:_** Ændringer bliver sendt som beskeder – ikke kald – så andre dele af systemet kan reagere uafhængigt.
- **_Robust og fleksibel:_** Kan nemt udvides med database, caching eller flere forbrugere senere.
- **_Enkel struktur:_** Al logik samles i PresenceService, mens resten af koden fokuserer på kommunikation og struktur.
  God udvikleroplevelse: Testbar, containeriseret og let at starte med Docker.

## Flow i servicen

Flowet i **Presence-microservicen** beskriver, hvordan data bevæger sig gennem systemet, når en brugers status ændres. Flowet beskriver, hvordan data bevæger sig gennem systemet, når en brugers status ændres.

### 1. API-kald modtages

En klient (fx frontend eller en anden service) sender et HTTP-kald til `/presence` for at oprette, opdatere eller hente en brugers status.

### 2. PresenceService håndterer logikken

API’et kalder `PresenceService`, som:

- Validerer input
- Opdaterer status i repository (fx fra _offline → online_)
- Sender et event, hvis status ændres

### 3. Event sendes til RabbitMQ

`RabbitMqMessageClient` publicerer beskeden (fx `UserPresenceChanged`) til den definerede RabbitMQ-exchange.

### 4. Andre services reagerer

F.eks. kan **Chat-service** vise brugeren som online, mens **Notification-service** kan sende en besked om, at brugeren er aktiv igen.

### 5. Heartbeat holder brugeren aktiv

`/presence/{userId}/heartbeat` opdaterer `updatedAt`-tiden, så brugeren forbliver markeret som online.  
Hvis der ikke modtages heartbeats i en periode, kan servicen automatisk markere brugeren som offline.

## Kom i gang / Quickstart

### 1) Start med Docker Compose

```bash
cd apps/presence-microservice
docker compose up --build -d
```

Dette starter **RabbitMQ** og **Presence API**. Compose venter automatisk, indtil RabbitMQ er klar.

### 2) Tjek Health Check

```bash
curl -s http://localhost:5136/health | jq .
```

Forvent `"status": "Healthy"` når alt kører som det skal.

### 3) Åbn Swagger (API-dokumentation)

- Swagger UI: [http://localhost:5136/swagger](http://localhost:5136/swagger)

Her kan du prøve endpoints direkte i browseren.

---

### (Valgfrit) Stop og ryd op

```bash
docker compose down
```

### (Valgfrit) Genstart uden cache

```bash
docker compose down
docker compose up --build -d
```

### Fejlfinding

- Health viser **Unhealthy** → Vent et par sekunder og prøv igen.
- Se logs:

```bash
docker logs presence-api --since 1m
docker logs bizcord-rabbitmq --since 1m
```

## Demo-kommandoer (Manual API test)

Du kan teste mikroservicen manuelt via `curl`-kommandoer i terminalem for hurtig testing - ellers er der altid POSTMAN
Disse viser hele flowet – fra oprettelse til sletning af en brugerstatus. Alle kommandoer returnerer JSON, så | jq . gør det nemmere at læse.

### 1) Hent alle brugeres status

```bash
curl -s http://localhost:5136/presence | jq .
```

### 2) Opret en ny brugerstatus

```bash
curl -s -X POST http://localhost:5136/presence \
  -H "Content-Type: application/json" \
  -d '{"userId":"u-1","status":"online"}' | jq .
```

### 3) Hent status for en specifik bruger

```bash
curl -s http://localhost:5136/presence/u-1 | jq .
```

### 4) Send et heartbeat (brugeren er stadig aktiv)

```bash
curl -s -X POST http://localhost:5136/presence/u-1/heartbeat | jq .
```

### 5) Opdater brugerens status til offline

```bash
curl -s -X PUT http://localhost:5136/presence/u-1 \
  -H "Content-Type: application/json" \
  -d '{"userId":"u-1","status":"offline"}' | jq .
```

### 6) Slet brugerens status

```bash
curl -i -X DELETE http://localhost:5136/presence/u-1
```

### 7) Tjek brugeren er fjernet

```bash
curl -s http://localhost:5136/presence | jq .
```

## Test

### Sådan kører du tests

Kør enhedstests og integrationstests hver for sig:

```bash
# Unit tests
dotnet test apps/presence-microservice/tests/Presence.Api.UnitTests

# Integration tests
dotnet test apps/presence-microservice/tests/Presence.Api.IntegrationTests
```

Eller kør alle tests fra roden af mikroservicen:

```bash
cd apps/presence-microservice
dotnet test
```

### Hvad bliver testet?

**Unit tests (hurtige, uden eksterne afhængigheder)**

- **Domain**
  - **Presence** (state-skift, idempotens: online→online udløser ingen event)
  - **UserId** (validering og case-insensitive lighed)
- **Application**
  - **PresenceService** (publicerer event ved status-skift, ingen publish ved heartbeat når brugeren allerede er online, retry på fejl)
- **Infrastructure**
  - **RabbitMqConfig** (bygger forbindelsesstrenge korrekt fra env/connection strings/fallbacks)

**Integration tests (end-to-end uden rigtig RabbitMQ)**

- API-endpoints via WebApplicationFactory<Program>:
  - **PUT /presence/{userId} (opret/opdater status)**
  - **GET /presence/{userId}, GET /presence**
  - **POST /presence/{userId}/heartbeat**
  - **DELETE /presence/{userId}**
- Hosted subscriber og rigtig bus fjernes i test-setup.
- Repository bruger in-memory-implementation.
- IMessageClient er mock’et (ingen netværk).

### Forventet output

Når tests passerer ser du noget i stil med:

```
Passed! - Failed: 0, Passed: XX, Skipped: 0
```

### (Valgfrit) Kør med code coverage

Kør tests med:

```bash
dotnet test --collect:"XPlat Code Coverage"
```

Coverage-filerne kan findes i TestResults-mappen.

## Designbeslutninger

### Hvorfor RabbitMQ?

- **Asynkronitet**: Status-ændringer behøver ikke blokere API’et. Beskeder sendes i baggrunden.
- **Løs kobling**: Andre services (notifikationer, analytics osv.) kan lytte på events uden at kende API’et.
- **Skalerbarhed**: Flere forbrugere kan kobles på, og vi kan skalere dem uafhængigt.
- **Robusthed**: Med simpel retry i `PresenceService` bliver midlertidige fejl håndteret pænt.

### Hvorfor splitte i `Shared` og `Api`?

- **Klare kontrakter**: DTO’er (fx `PresenceDto`, `PresenceUpsertRequest`) ligger i `Shared/v1`, så de kan genbruges af andre services.
- **Versionering**: `v1`-mappe gør det nemt at introducere `v2` senere uden at ødelægge eksisterende brugere.
- **Renere afhængigheder**: API-projektet refererer kontrakterne, men behøver ikke kende andres interne detaljer.

### Hvordan jeg har gjort strukturen enkel

- **Minimal APIs** i `Program.cs` i stedet for controllere → færre filer og mere overskueligt.
- **Tynde endpoints, tyk service**: Al forretningslogik ligger i `PresenceService`, så API-laget er simpelt.
- **Abstraktion af beskedbus** med `IMessageClient` → let at skifte RabbitMQ ud med fx Kafka senere.
- **In-memory repository** til nuværende scope → hurtig udvikling og nem test (kan senere byttes til DB).
- **Healthcheck** for RabbitMQ → tydelig driftstilstand via `/health`.
- **Docker Compose**: Starter RabbitMQ og API sammen og venter på, at RabbitMQ er klar.
- **Tests opdelt** i unit og integration → hurtige, stabile tests der dækker både logik og endpoints.

## Faglige overvejelser

Under udviklingen af Presence-microservicen har jeg haft fokus på at bruge principper og teknologier, som gør løsningen robust, skalerbar og let at vedligeholde.

### Microservice principper

Servicen er bygget ud fra tankegangen om **én funktion – ét ansvar**.  
Den kører uafhængigt af andre systemer, men kan stadig samarbejde gennem RabbitMQ.  
Det gør arkitekturen fleksibel og nem at udvide uden at påvirke de andre services.

### Asynkron kommunikation

Ved at bruge **RabbitMQ** kan servicen sende beskeder uden at vente på svar.  
Det betyder, at systemet fortsætter med at fungere, selv hvis andre services er optaget.  
Denne måde at kommunikere på kaldes **asynkronitet** og er vigtig for at opnå løs kobling og høj ydeevne.

### Dependency Injection

Hele systemet er bygget op omkring **Dependency Injection (DI)** i .NET.  
Det gør det muligt at udskifte dele af systemet – som f.eks. repository eller message client – uden at ændre selve logikken.  
Det skaber løs kobling og gør test meget nemmere.

### Teststrategi

Testene følger **Test Pyramid-princippet** – mange hurtige unit tests og færre integrationstests.  
Unit tests tjekker den indre logik, mens integrationstests sikrer, at API’et fungerer som helhed.  
Det giver hurtig feedback og stabile builds.

### Containerisering og drift

Med **Docker og Docker Compose** kan hele systemet startes med ét kommando, uanset miljø.  
Health checks bruges til at overvåge, at både API’et og RabbitMQ fungerer som de skal.  
Dette giver en løsning, der er let at køre, dele og skalere.

### Skalerbarhed og fremtid

Arkitekturen gør det muligt at køre flere instanser af API’et samtidig, og RabbitMQ sørger for, at beskeder håndteres korrekt.  
Strukturen er desuden klar til udvidelser som database, notifikationer eller metrics-overvågning i fremtiden.
