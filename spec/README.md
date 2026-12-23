# The spec — the contract between a Core and the site, written where every side can check it

`src/` holds the rules, `corpus/` what they must answer. This folder holds **the artefacts the
products exchange** — the files, the routes, the events — described so that a second Core, in
another language, can be written without reading a line of C#, and so that no side can drift from
the description without a check turning red.

🔴 **Every artefact here has a consumer on each side that fails if the description lies.** A schema
nobody validates is a document that rots; this project measured what a summary is worth against
the code. So each artefact ships with its **cases** — documents that are well formed and documents
that are not, with what a reader must derive from them — and:

| side | what it runs | what it proves |
|---|---|---|
| the spec itself | `check-spec.py` (root, Python `jsonschema`) | the schema agrees with its own cases, and the site's copy is the source |
| the mod | `tests/UnityGameTranslator.Core.Checks` | the mod's reader derives from each case what the case says |
| the site | `tests/Unit/*SpecTest.php` (PHPUnit) | the site accepts and refuses at upload what the case says |

The site cannot consume C#, so it carries a copy: `website/resources/spec/`, put there by
`sync-common.ps1` and refused by `check-spec.py` when it diverges — the same road as the catalogue.

## Layout

```
spec/
  manifest.json            schema_version, the artefacts every checker must load
  <artefact>/schema.json   JSON Schema 2020-12 of the WRITTEN form — what a Core must produce
  <artefact>/cases.json    the documents, and the verdicts
  api-v1/openapi.json      OpenAPI 3.1 of the site's API: routes, bodies, headers, closed words
  api-v1/cases.json        contract cases: a setup, a request, the response — replayed and read
  api-v1/benchmark-suites.json  the tests of AI models a client may publish: their cases by version, held by the site and by UGT Manager
  sse-events/sse-events.json  the four streams: wire format, channels, stored replays, events and their data
  sse-events/cases.json    what the site publishes, what a parser yields from the wire, what a reader derives
  config/schema.json       config.json: every key, its default, who writes it (x-writer), the migrations
  config/cases.json        files as written today and by older builds: written / read (mod) / manager verdicts
  translation-file/moments.md  WHEN each `_` key and the ancestors move — download, upload, merge, fork, restore — and what holds each moment
  translation-file/moments.json  the same moments as sequences of acts, replayed by the mod's TranslationStoreChecks and the Manager's MomentsContractChecks
  completion.md            what a pass of Smart does to a translation somebody made (`Completion`), and how a person's lines write a term (`TermEvidence`)
  translation-file/format.md  the format of a file, what a client reads, what a server keeps, and who may send what to whom
  translation-file/failures.md  the failures file beside a translation: its name, its shape, how it is read and written, that nothing uploads it
  translation-file/failures.json  its cases (a document, what is read, what is written back), replayed by the mod's FailureStoreChecks
  screens/schema.json      the closed vocabulary a screen of the mod is described in (card, stack, row, spacer, label, button — slots and acts)
  screens/<screen>.json    one document per screen described in data, embedded in the mod and built by its ScreenBuilder; a second Core draws the same file with its own
  texts-seen/schema.json   the text systems a game SHOWED while the mod ran (texts-seen.json, beside config.json) — vocabulary in src/TextSystems.cs
  texts-seen/cases.json    files and the line the Manager derives (`manager.line`, held by its TextsSeenContractChecks)
```

## `screens` — a screen described in data

A document says the SHAPE of a window — identity, size, chrome, the tree of its body, the row of
its footer — in a closed vocabulary, plus what it asks of the code: `bind` slots written at show
time and `act` verbs handled. It never says a rule: what a label shows or whether a verb is
offered is decided in code from the facts. `check-spec.py` holds every document to the schema and
the schema's `kind` list to the mod's `ScreenDocument.Kinds`; `ScreenDocumentChecks` (mod) parses
every document and holds the refusals. Framing, pilot and what remains: `analyse/ecrans-en-donnees.md`.

```

```

## `config` — the mod's settings for one game

`schema.json` is the written form at `config_version` 3 with, on every key, `x-writer`: `mod`,
`both` (the Manager writes it too — the sub-contract a Core must honour to be configurable by the
Manager), `manager-reads`, or `migration`. `x-migrations` lists every older shape and what it
becomes; `x-secrets` the at-rest format. Three verdicts per case:

| verdict | who runs it | what it proves |
|---|---|---|
| `written` | `check-spec.py` | the document is the current form (`false` for an older shape that is still read) |
| `read` | `ConfigSpecChecks` (mod) over `Engine/ModConfig` | what the mod derives once parsed and migrated — Newtonsoft, then `CompleteSyncFromRaw`, in LoadConfig's order |
| `manager` | `ConfigContractChecks` (Manager) over `GameConfigWriter.Read` | what the Manager shows of a game's setup, read off a game folder made for the case |

## The moments

`translation-file/moments.md` is prose on purpose: a schema says what a file looks like, not
when `_source.hash`, `_local_changes` and the ancestors move. Each moment names its field, the
code that implements it today, and the check that holds it — or says that none does.

## `sse-events` — the streams

What the relay (`website/sse-server/server.js`) writes on its four streams and how the site feeds
it through Redis: channels, the messages stored for a client that was not listening (delivered
once, or replayed), the wire grammar (`retry: 3000`, `id:` per connection, `: heartbeat` every
15 s), the refusals, and the client's own contract (backoff, heartbeat timeout, what is final,
`code: revoked`). Three kinds of case:

| kind | who runs it | what it proves |
|---|---|---|
| `publish` | `tests/Unit/SsePublisherContractTest.php` | for each `SsePublisher` method, the channel, the message and what is stored, with which TTL |
| `frame` | `SseEventsChecks` over `Engine/SseStream` | bytes in the relay's own format yield these events, this retry, this last id, and stop for this reason |
| `read` | `SseEventsChecks` over `Engine/ApiReaders` | an event's data derives these values — including `state` read OVER a previous state, the sequence rule the stream imposes |

⚠ The relay itself has no executor: it is one file without exports. Its format is described from
a reading of `server.js` and proved from the other end, by the frames the parser is held to.

## `api-v1` — the contract over HTTP

The 29 routes of `website/routes/api.php`, each with its parameters, bodies, headers, refusals
and throttle, and the four rules every client applies (in the document's own description: absent
means unknown, errors carry a sentence, names never codes, declarations never proofs). Its cases
are **contract cases** rather than documents:

```json
{ "id": "api-v1/check-uuid/somebody-elses-main",
  "setup": "lineage",
  "request": { "method": "GET", "path": "/translations/check-uuid", "as": "carol", "query": { "uuid": "…" } },
  "response": { "status": 200, "body": { "exists": true, "role": "none", "main": { "uploader": "alice" } } },
  "read": { "reader": "check_uuid", "expects": { "IsOwner": false, "MainUsername": "alice" } },
  "why": "told BEFORE the click, to the one person it is for" }
```

| side | what it runs | what it proves |
|---|---|---|
| the spec itself | `check-spec.py` | every case's request and response body fits the operation's schema, and every case names a route the document has |
| the site | `tests/Feature/ApiContractTest.php` | built from `setup`, the site answers `request` with `response` — and the whole answer fits the schema (`required`, types, closed words) |
| the mod | `ApiContractChecks` over `Engine/ApiReaders` | the mod's reader derives from `response.body` what `read.expects` says |
| the routes | `ApiContractTest::the_document_names_every_route_and_no_other` | `Route::getRoutes()` under `api/v1` and the document's paths are the same set |

Bodies match **partially** (the keys a case names must match, the rest is not judged) so that an
additive field never breaks a case; `{"$absent": true}` says a key must NOT be there. The markers
(`$is`, `$ref`, `$contains`, `$json`) and the setup shape are described at the top of the file.

## Two verdicts per case, and they can differ

```json
{ "id": "translation-file/line/tag-m-is-legacy",
  "document": { "_uuid": "…", "Play": { "v": "Jouer", "t": "M" } },
  "written": false,
  "upload": "accepted",
  "read": { "lines": {}, "stranded_interface": 1 },
  "why": "M is the interface's tag; a current Core never writes it into this file, the site still accepts one written before the split" }
```

- `written` — does the document conform to the schema, i.e. is it what a **current Core must
  write**. Checked by `check-spec.py`.
- `upload` — `accepted` or `refused`: what the site does with it at `POST /api/v1/translations`.
  Checked by PHPUnit.
- `read` — what a **reader** derives, when a reader can read it at all: the mod's, the Manager's,
  a Core's. `"read": "throws"` when the document must be refused whole. Checked by the mod.
- `site` — what the **door** derives at upload (`line_count`, `tag_counts` by band), on the file
  as sent: a reader normalises and merges, the door counts what it was given. Checked by PHPUnit.

⚠ **A case with `written: false` and `upload: accepted` is a tolerance of the site**, kept for
files written by older mods. They are listed on purpose: they are the difference between the
strict form and the door, and closing one is a decision about the mods still in the field, not a
tidy-up. `grep -n '"written": false' -A1` finds them.

## Answers

Objects in `read` are compared **partially**: the keys a case names must match, keys it does not
name are not looked at. `lines` is exact: the keys named are all the lines, each `{v, t}` and `i`
when named. Absent metadata reads as the reader's default (`null`, `0`, `false`), never as the
previous file's value — that is the whole point of `LoadedFile`.

## One Unicode, and what a port may ask its engine

The project has ONE Unicode version, written in `UNICODE_VERSION` (never « latest »). Every question about what a
character IS — a letter, a number, white space, its capital, whether it joins a word — is answered by tables generated
from it (`UnicodeCategories`, `KeyChars`, `Names`, `Casing`, `WordGlue`), not by the runtime: .NET 8, PHP 8.4 (PCRE2 10.44)
and a browser's ICU each know a different Unicode, none of them 18.0.0 (measured 2026-11-14), and a game's Mono and IL2CPP
know fewer letters still. `common/tests/.../runtime-unicode.baseline` counts what remains, down to zero.

**A port that has to answer « letter » or « number » as the socle does reads the table the socle ships, never its own
engine's `\p{L}` / `\p{N}`.** That file does not exist yet, because no port asks the question today (the site keeps its engine's
`\p{L}\p{N}` for `GameNaming::flatten`, and its `game_names` vectors only use characters its engine knows). The day one does,
it is `corpus/data/letters-and-numbers.json` — the ranges of L and N as a flat `[first, last, …]` array, generated by
`tools/generate-general-category.py` from `UNICODE_VERSION` like `corpus/data/first-letter.json` — and the port reads it by
binary search. Until then, a vector shared with a port uses characters every engine involved knows, and a test says which.

Names are compared and ordered by `Names` (the simple capital of each code point; no bridge between ASCII and the rest), a text
declared ASCII (a header, an extension, a digest, a code) by `Ascii` — never by the engine's case-insensitive comparison.

## One fact, one wording — `wording.json`

A sentence the site and the mod both say (« “words” is a new form of “term”. Apply to: », « All texts », « Only this text ») is written ONCE in
`spec/wording.json`: its English text with its parameters as `{name}`, the key the site writes it under in `website/lang/en.json` (`null` when only
the mod says it, with the reason), and the screen nodes of `screens/` that carry it. `check-spec.py` holds it: the site's English value is that text
(`:name` read as `{name}`), each named node says exactly it, and a text of a screen that repeats an entry without being named is a duplicate that
will diverge — reported. It is the English SOURCE both products read; the site's 19 other languages and the mod's own interface wording stay what they
are. The file lives HERE and not in `screens/`: every `.json` of that folder is embedded in the mod and parsed as a screen.
