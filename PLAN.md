# MelodyMap - Version 1 Plan

A website that sorts a playlist by **song language** and **artist nationality**, shows the groups, lets you click an artist to see their songs, and plays 30-second previews.

This file is the source of truth. Follow it. If something is not in this file, do not add it.

## 1. Rules for the AI writing the code

- The owner is a beginner and will review everything. Write simple, readable C#. Add short comments that explain *why*, not just what.
- Do **one task at a time** from section 8. Stop after each task and summarize what changed and which files were touched.
- Keep changes small. Do not refactor or add features that are not in this plan.
- No paid services. No API keys. No secrets in the repo. No database server in version 1.
- Keep business logic (grouping, parsing, classification) in `MelodyMap.Core`, separate from the web layer, so it can be tested.
- Every grouping or parsing function needs unit tests, including edge cases (empty input, wrong capitalization, extra spaces, duplicates, missing values).
- Any call to an outside service must handle failure (timeout, no result, wrong result) without crashing the page.

## 2. Tech stack

- C# with the installed .NET SDK, ASP.NET Core **Razor Pages** (no separate JavaScript frontend).
- xUnit for tests.
- Data stored in a JSON file (`songs.json`) for version 1.
- Runs on localhost first. Hosting is decided later (around Day 9).

## 3. Folder layout

```
MelodyMap/
  MelodyMap.Core/     models, parsing, grouping, classification (no web code)
  MelodyMap.Tests/    xUnit tests for Core
  MelodyMap.Web/      Razor Pages site
  data/songs.json     hand-checked dataset
  PLAN.md
  README.md
```

## 4. Data model

`Song`: `Title`, `Artist`, `Language`, `ArtistNationality`, `Source`, `Confidence`.

- `Language`: English name with a capital letter (`Hindi`, `Korean`, `Punjabi`). Use `Unknown` when not known.
- `ArtistNationality`: the country the artist is **from** (origin), not where they live now. Use one fixed spelling per country (`India`, `South Korea`, `USA`). Use `Unknown` when not known. If it is unclear, use `Unknown`. Keep it as hand-checked data in `songs.json`.
- `Source`: `dataset`, `rule`, or `user`. Source is user when the label came from the user's own CSV (the Language or ArtistNationality columns). The dataset must never overwrite it.
- `Confidence`: `high`, `medium`, `low`, or `unknown`.
- Language and artist nationality are **separate** fields. Never derive one from the other without marking it as low confidence.
- Group keys must be consistent: compare ignoring capitalization and extra spaces.

## 5. What version 1 must do

1. **Input:** paste a list (one song per line, `Title - Artist`), upload a CSV, or click "Try a sample playlist". CSV uploads are capped at 100 songs and pasted lists at 50. Extra rows are ignored and reported in one message.
2. **Classify:** look each song up in `songs.json` (match on title + artist, ignoring case and spaces). Songs not found go to `Unknown` for now.
3. **Group:** show results grouped by language and, with a switch, grouped by artist nationality. Show the count per group.
4. **Artist view:** clicking an artist shows their songs.
5. **Previews:** for each song, look up a 30-second preview with the iTunes Search API (`https://itunes.apple.com/search?term=...&entity=song&limit=1`, no key needed). Accept the result only if the artist name appears in the returned `artistName` (it can list several artists). Cache results in memory. If there is no match, show the song without a preview.
6. **Open in Spotify:** a plain Spotify search link built from title and artist. Do not use the Spotify API.
7. **Never mix up** the iTunes `country` field (store region) with the artist's nationality.

## 6. Should-have (only after section 5 works)

- Language guess from the title's writing system (Devanagari, Hangul, Japanese, etc.). Latin-script titles stay `Unknown` or `low` confidence.
- Optional artist nationality lookup from MusicBrainz (free). Always mark it `low` or `medium` confidence with source `rule`. Must send a descriptive User-Agent, make at most 1 request per second, and cache results.
- Let the user correct a classification for the current session.

## 7. Out of scope for version 1

Spotify login or API, playlist creation in Spotify, paid AI classification, user accounts or Google sign-in, artist photos, a database server, deployment.

Planned for version 2 (do not add now): a separate `BaseCountry` field for where the artist lives. It stays separate from `ArtistNationality`, which is where the artist is from.

## 8. Task order

1. Create the solution with the three projects. Move the existing `Song` class and the grouping code into `MelodyMap.Core`. Run `dotnet test`.
2. Add GroupSummary (Name, Count, Songs) and a SongOrganizer class that returns summaries from SongGrouping, sorted by count (largest first, ties A to Z, 'Unknown' always last), with tests.
3. Add the pasted-list parser and CSV reader, with tests.
4. Add `songs.json` loading and lookup, with tests.
5. Build the Razor Pages: input page, results page, artist page.
6. Add the iTunes preview service and the Spotify search link.
7. Add the should-have items from section 6, one at a time.
8. Write the README with screenshots and setup steps.

## 9. Done means

- The site runs on localhost with `dotnet run`.
- Sample playlist works for a first-time visitor with no setup.
- Tests pass.
- README explains what it does, how to run it, what is planned next, and that AI assisted the coding.

Known issue: a group's display name uses the first spelling seen (for example "english" or "unknown"). Fix before the web pages: show a consistent name, and update the two tests that currently accept the old behavior.

Known limits (mention in README):
- A pasted line with several artists ("Song - Artist 1 - Artist 2") splits on the last " - ", so the extra artist ends up in the title.
- A stray quote in a CSV that is later paired with another quote can merge rows without an error message.
- The CSV reader only accepts the column names Title and Artist (alternate names from other tools are not recognized yet).

Known limits (mention in README):
- Dataset matching needs the same title spelling, so alternate spellings of Hindi titles will not match.
- Source and Confidence describe the whole song, not each field separately.

Known limits (preview matching):
- Accents are not ignored: "Beyoncé" will not match a request typed as "Beyonce".
- Instrumental, karaoke, remix or live versions can match when the title contains the requested title; the first accepted result from Apple is used.
- Apostrophes split words ("Don't" becomes "don" and "t") on both sides, so it still matches, but unusual punctuation may cause misses.

Known limits (preview matching), continued:
- A result whose title is a shorter run of words inside the requested title can match (for example "Love" for "Love Story") if the artist matches too.
- Invisible joiner characters that some Hindi text uses (zero-width joiner, U+200D and U+200C) end a word in the middle, so a title written with them may fail to match. The same goes for rare characters outside the basic Unicode range.