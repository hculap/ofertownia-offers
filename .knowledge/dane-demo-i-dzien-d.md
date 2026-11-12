# Dane demo i dzień D

Notatka z 2026-11-03, po pierwszym uruchomieniu obrazu na wspólnym środowisku demo.

- `seed/offers-seed.json` jest kopią pliku z `ofertownia-platform` (`seed/out/`). Nie poprawiamy go
  ręcznie, tylko kopiujemy nową wersję.
- Daty w pliku mają postać `D<±dni>T<GG>:<MM>`, czyli dzień D o północy UTC plus przesunięcie.
  Dzień D podajemy przy starcie: `Seed__DataDay=yyyy-MM-dd`. Bez niego, przy `Seed__Enabled=true`,
  usługa nie wystartuje.
- Ładowanie działa tylko na pustej bazie (brak wierszy w `offers`) i w jednej transakcji. Żeby wczytać
  dane od nowa z innym dniem D, trzeba usunąć bazę i uruchomić usługę ponownie.
- Identyfikatory z pliku (pracodawcy 1–4, ogłoszenia 101–140) są wstawiane wprost. Nowe ogłoszenia
  dostają identyfikatory od 1001, więc nie zderzają się z danymi demo.
- Wyświetlenia (ok. 25 tys. wierszy) idą przez `COPY … (format binary)`. Start na pustej bazie,
  z migracjami i danymi, trwa około dwóch sekund.
