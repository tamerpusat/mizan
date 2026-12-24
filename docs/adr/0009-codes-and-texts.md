# 9. The server sends codes, the browser speaks the language

## Context

The interface is in Turkish and English, and people switch while they are using it.

## Decision

The server never writes a sentence for a customer. Errors have codes (`Wallet.InsufficientFunds`), validation
errors have a code per field, and notifications are stored as data: what happened, how much, from whom. The
browser has one dictionary per language and writes the sentence when it is shown. That is why old
notifications change their language too.

Amounts and dates are formatted with the browser's own `Intl`.

## Alternatives

Resource files on the server and an `Accept-Language` header are the usual way in ASP.NET Core. Stored texts
would then keep the language of the day they were written, and an app with its own style of speaking would
need a new version of the server for every new sentence.

## Consequences

A code without a text would leave the user with an English fallback. `TranslationTests` collects every code
that the server can send and every text that the screens ask for, and fails if one is missing in either
language.
