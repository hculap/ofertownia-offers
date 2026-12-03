# OFT-7 — Clarifications

Source: grilling interview with the product owner, 2026-12-03. Jira: OFT-7

## Decisions
- Work mode values in the API are `onsite`, `hybrid` and `remote`; the Polish labels (stacjonarna, hybrydowa, zdalna) live only in the apps — consistent with the other API enumerations (lowercase English strings).
- Existing offers get `onsite` — that is how almost all of them work today; employers can change it on edit.
- A draft may have no work mode; publishing an offer without a work mode fails with 400 — employers can save a draft early, but a candidate never sees a published offer without a consciously chosen work mode.
- A remote offer still has a city (the company's seat); the city field stays required — no change to the `city` contract, the candidate cards and the employer tiles keep relying on it.
- The city filter does not hide remote offers: a list filtered by city returns the offers from that city plus all remote offers — a candidate looking for a job in Kraków should also see the remote offers.
- The work mode filter accepts several comma-separated values (`workMode=hybrid,remote`) — matches the ticket example (hybrid and remote at once).
- `OfferPublished` gets a new `workMode` field; the other fields stay unchanged — additive change, nothing consumes the event today.
- 400 errors use the error format from the contract, the same as the existing validations — one error format for the apps to handle.

## Acceptance criteria (refined)
- `GET /offers` accepts a `workMode` filter with one or several comma-separated values (`workMode=hybrid,remote`).
- `GET /offers?city=<city>` returns the offers from that city plus all remote offers. *(added)*
- `GET /offers/{id}` and the employer API responses return `workMode`.
- The employer sets the work mode when creating and when editing an offer; a draft may be saved without it. *(changed: work mode optional on drafts)*
- Publishing an offer that has no work mode returns 400 in the contract error format. *(added)*
- An unknown work mode value in the filter or in the request body returns 400 in the contract error format.
- Existing offers have work mode `onsite` after the change. *(added)*
- `OfferPublished` contains `workMode`; the other fields are unchanged.
- The contract in `contracts/provided/` is updated; `city` stays required. *(changed: city stays required)*

## Out of scope
- Changes in the candidate app and in the employer panel (separate tickets).
