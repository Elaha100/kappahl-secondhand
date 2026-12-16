# 05 – Design

## 1. Designens syfte

Systemet ska ha en enkel, modern och användarvänlig design
som gör det lätt för personalen att arbeta effektivt.
Varje användarroll får tillgång till de funktioner
som behövs för respektive arbetsuppgift.

## 2. Designval och motivering

- **Tydlig navigering:** Varje roll har en anpassad meny
  för att snabbt hitta rätt funktioner.

- **Enkelt registreringsformulär:** Färdiga vallistor
  minskar risken för felaktiga uppgifter.

- **Tydliga knappar för skick A, B och C:** Personalen
  kan snabbt bedöma plaggets skick utan onödiga klick.

- **Automatiskt prisförslag:** Priset visas direkt
  för att förenkla och förtydliga prissättningen.

- **Spara och registrera nästa:** Flera plagg kan
  registreras inom samma inlämning.

- **Tydligt plaggnummer:** Personalen kan enkelt
  överföra numret till plaggets prislapp.

- **Bekräftelser och felmeddelanden:** Minskar risken
  för felaktiga statusändringar och registreringar.

- **Konsekvent design:** Samma färger, knappar och
  struktur används genom hela systemet.

## 3. Färg och utseende

Designen utgår från en ljus bakgrund, mörkgrön
accentfärg och tydlig text. Utseendet ska vara
professionellt, lättläst och anpassat för både
dator och mindre skärmar.

## 4. Planerade vyer

| ID | Vy | Användarroll |
|---|---|---|
| V01 | Inloggning | Alla |
| V02 | Registrera plagg | Butikspersonal |
| V03 | Butikens plagg | Butikspersonal |
| V04 | Plaggdetaljer | Butikspersonal |
| V05 | Återvinning | Butikspersonal |
| V06 | Statistik | Samordnare |
| V07 | Plaggöversikt | Samordnare |
| V08 | Kategorier och prisregler | Samordnare |
| V09 | Användarhantering | Administratör |
| V10 | Butikshantering | Administratör |


## 5. Skisser

Sex handritade skisser fördelade på tre bilder.
Skisserna visar hur menyer, knappar, formulär
och information placeras i systemet.

Designarbetet genomfördes med stöd av Claude
(se `docs/ai-logg.md`). Alla namn och siffror
är påhittade.

### Skiss 1 och 2 – Inloggning och registrering

- V01 – Inloggning (Alla)
- V02 – Registrera plagg (Butikspersonal)

![Inloggning och registrering](skisser/01-inloggning-registrering.webp)

### Skiss 3 och 4 – Butikens plagg och statistik

- V03 – Butikens plagg (Butikspersonal)
- V06 – Statistik (Samordnare)

![Butikens plagg och statistik](skisser/02-butikens-plagg-statistik.webp)

### Skiss 5 och 6 – Prisregler och användarhantering

- V08 – Kategorier och prisregler (Samordnare)
- V09 – Användarhantering (Administratör)

![Prisregler och användarhantering](skisser/03-prisregler-anvandarhantering.webp)

### Viktiga designbeslut i skisserna

- Registreringen är byggd för snabbhet med tydliga
  val för storlek och skick samt automatiskt prisförslag.
- Varumärket styr storlekslistan: Kappahl XS–XXL,
  Newbie i centimeter.
- Butikspersonal ser bara sin egen butiks plagg.
- Samordnaren har läsläge för plagg och sätter
  grundpriser. Nya prisregler gäller nya plagg.
- Administratören ser bara användare och butiker,
  aldrig plagg eller statistik.


## 6. Wireframes

Wireframes för systemets tio planerade vyer.
Samtliga vyer bygger på kundkraven, use cases
och user stories.

### V01 – Inloggning

<img width="1311" height="924" alt="V01 – Inloggning" src="https://github.com/user-attachments/assets/4bc48c53-e982-4fc4-832c-17bfd6733fbf" />

### V02 – Registrera plagg

<img width="1176" height="1029" alt="V02 – Registrera plagg" src="https://github.com/user-attachments/assets/f1af3f8b-a9a1-4d83-9bfe-63db007fd886" />

### V03 – Butikens plagg

<img width="1261" height="952" alt="V03 – Butikens plagg" src="https://github.com/user-attachments/assets/dc845a27-f56c-424e-8432-336e34886a4a" />

### V04 – Plaggdetaljer

![V04 – Plaggdetaljer](wireframes/V04-plaggdetaljer.png)

### V05 – Återvinning

![V05 – Återvinning](wireframes/V05-atervinning.png)

### V06 – Statistik

<img width="1202" height="1008" alt="V06 – Statistik" src="https://github.com/user-attachments/assets/fc8a5a5a-a35b-400c-9833-80dd11f9388b" />

### V07 – Plaggöversikt

![V07 – Plaggöversikt](wireframes/V07-plaggoversikt.png)

### V08 – Kategorier och prisregler

<img width="1164" height="1036" alt="V08 – Kategorier och prisregler" src="https://github.com/user-attachments/assets/679d4bbf-8d96-438e-81dc-4ed808639d0f" />

### V09 – Användarhantering

<img width="1148" height="1050" alt="V09 – Användarhantering" src="https://github.com/user-attachments/assets/64a464ec-3744-46fa-b49e-eca1ae071397" />

### V10 – Butikshantering

![V10 – Butikshantering](wireframes/V10-butikshantering.png)


## 7. Klickbar prototyp

[Öppna Second Hand Manager](https://claude.ai/artifact/8SvTDmCkJeKD5yKkLi8Lum)

Prototypen visar huvudflödena för butikspersonal,
samordnare och administratör med påhittad exempeldata.


## 8. Koppling till kundkrav

Designen utgår från kundsvaren, use cases och
user stories. Registreringsflödet prioriteras
eftersom kundens mål är att registrera varje
plagg på under 60 sekunder.
