# Wygasanie ogłoszeń

Notatka z 2026-10-20, po dodaniu zadania w tle.

- Publikacja ustawia `published_at = teraz` i `expires_at = teraz + 30 dni` (`OfferRules.PublicationPeriod`).
- `OfferExpirationJob` działa raz zaraz po starcie, a potem co `Expiration:IntervalSeconds` (domyślnie 60 s).
  Jedno polecenie `update … where status = 'published' and expires_at <= now returning …` zmienia status
  na `expired`, a dla każdego zwróconego wiersza wysyłamy `OfferExpired`. Przy kilku instancjach usługi
  ten sam wiersz zmieni tylko jedna z nich, więc zdarzenie nie dubluje się.
- Ogłoszenie wygasłe: nie ma go na liście `/offers`, ale `/offers/{id}` je zwraca, a
  `/internal/offers/{id}` ma `acceptsApplications: false`. Pracodawca może je zarchiwizować.
- Godzina w zadaniu i w testach pochodzi z `TimeProvider`. Testy API przesuwają `FakeTimeProvider`
  i wołają `OfferExpiration` bezpośrednio, bo pętla w tle jest w testach wyłączona.
- Błąd jednego przebiegu (np. brak bazy) jest logowany, a zadanie próbuje ponownie w następnym cyklu.
