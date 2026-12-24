# MelodyMap

Sort a playlist by **song language** and **artist nationality**, browse it by artist, and hear 30-second previews.

> **Live demo:** [add the link here after deployment]
>
> **Screenshots:** [add 3: the input page, the grouped results, and a song page with the preview player]

## What it does

- Paste a list of songs (`Title - Artist`, one per line, up to 50), upload a CSV (up to 100 songs, 1 MB), or click **Try a sample playlist**.
- Each song is looked up in a curated dataset (`data/songs.json`) and labelled with a language and the country the artist is from. A song that is not in the dataset stays `Unknown`. The app does not guess.
- Results are grouped by language or by artist nationality, with song counts, the largest group first and `Unknown` last.
- Click an artist to see their songs. Open a song to play a 30-second preview (from Apple's iTunes Search API) and jump to a Spotify search.
- Problems in your input, such as a line with no dash or a CSV row with no title, are listed with line numbers instead of making the page fail.

## Why language and nationality are separate

An Indian artist can sing in English (Hanumankind, *Big Dawgs*), and a Korean group can release an English song (BTS, *Dynamite*). So MelodyMap keeps two separate labels. Each song also records where its labels came from (`dataset` or `user`) and how confident they are.

## Tech

- C# / .NET 10, ASP.NET Core Razor Pages
- Bootstrap CSS, no JavaScript
- xUnit tests
- No database: the dataset is a JSON file

## Project structure

```
MelodyMap.Core/    models, input parsing, CSV reader, dataset lookup, grouping, preview matching
MelodyMap.Web/     Razor Pages, preview service, caching, rate limits, security headers
MelodyMap.Tests/   xUnit tests
data/songs.json    the labelled dataset
PLAN.md            the build plan the code was written against
```

The Core project contains no web code, so all the sorting and matching logic is tested without a browser.

## Run it locally

Requirements: the .NET 10 SDK.

```
git clone [add your repository URL]
cd MelodyMap
dotnet run --project MelodyMap.Web
```

Open the address printed in the terminal. To run the tests:

```
dotnet test MelodyMap.sln
```

## Input formats

**Pasted list:** one song per line as `Title - Artist`. The text is split at the last ` - `, so titles that contain a dash still work. En dashes and em dashes are accepted too.

**CSV:** a header row with `Title` and `Artist` (any capitalization, any column order). `Language` and `ArtistNationality` are optional. Labels you provide are kept and marked as `user`. If you export from Excel, choose **CSV UTF-8** so Hindi and Korean titles are not garbled.

## Dataset

`data/songs.json` is a JSON array of objects with `Title`, `Artist`, `Language` and `ArtistNationality`.

- `Language` is the English name of the language, or `Instrumental` for songs with no lyrics, or `Unknown`.
- `ArtistNationality` is the country the artist is **from**, not where they live now. One fixed spelling per country. `Unknown` when it is unclear.
- A test checks every row against these rules. <!-- Keep this line only after the dataset validation test (Task 10) is merged. -->

**How the dataset was built:** [write two or three sentences: where the songs came from, who added the labels, and how you checked them. Be specific and honest about any labels that were not verified.]

## Design decisions

- **Unknown instead of guessing.** A wrong label is worse than a missing one.
- **Safe preview matching.** A preview is accepted only if the artist and the title match as whole words. Remixes, lo-fi, karaoke and live versions are rejected unless you asked for one. Audio and cover art are only allowed from Apple's servers.
- **Limits.** Requests to Apple are capped across the whole app and per visitor, and lookups are cached, to stay within Apple's rate limits.
- **Security.** A strict Content-Security-Policy that allows no scripts, anti-forgery tokens on forms, request-size limits, uploads read in memory and never saved to disk, and no unescaped output.
- **Small steps.** The project was built one task at a time against `PLAN.md`, with tests for each task.

## Privacy

- A pasted playlist is kept in the server's memory for up to 30 minutes, reachable only through a random link. It is never written to disk, and there are no accounts.
- When a preview plays, your browser loads the audio and cover art directly from Apple's servers, so Apple can see your IP address.
- MelodyMap does not use Spotify's login or API. "Open in Spotify" is a plain search link.

## Known limits

- Dataset matching needs the same words in the title. Alternate spellings of Hindi titles, which are written in English letters, will not match.
- One language label per song. Songs that mix languages get one.
- `Source` and `Confidence` describe the whole song, not each label separately.
- A pasted line with several artists (`Song - Artist 1 - Artist 2`) is split at the last ` - `, so the extra artist ends up in the title.
- The CSV reader only recognizes the header names `Title` and `Artist`. A stray quote in a CSV can merge rows without an error message.
- Preview matching does not ignore accents (`Beyoncé` will not match `Beyonce`). It only knows English version words, and a song on an album whose name contains a word like "Live" is skipped.
- Two visitors opening the same uncached song at the same moment both ask Apple. The limits keep this bounded.
- The artist page matches the full artist text, so `Udit Narayan` and `Udit Narayan & Alka Yagnik` count as different artists.
- Text copied in different Unicode forms, or containing invisible characters, may fail to match.
- Results disappear after 30 minutes or when the server restarts.
- The dataset reflects one person's taste and is small, so most songs outside it show as `Unknown`.
- Dataset matching ignores brackets and anything after a spaced dash in the title, so a remix or live version gets the same labels as the original.
- Only the first artist of a dataset entry is matched, so a song filed under a featured artist alone will not match.
- A short requested artist name that is part of a longer first-artist name can match, if the title also matches.

## Roadmap

- `BaseCountry`: where the artist lives, as a separate field from where they are from.
- Spotify login and creating sorted playlists, if Spotify's developer rules allow it for a project like this.
- A larger dataset, language guesses from the title's writing system, and an artist-country lookup from MusicBrainz.

## Built with AI assistance

Most of the code was written by an AI coding assistant (Google Antigravity), following a written plan. I wrote the plan with help from an AI assistant, reviewed each task, ran the tests myself, and can explain how every part works. [Edit this paragraph so it says exactly what you did.]

## Credits

Previews and cover art come from Apple's iTunes Search API. MelodyMap is not affiliated with Spotify or Apple.