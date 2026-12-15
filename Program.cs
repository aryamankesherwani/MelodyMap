
var song1 = new Song { Title = "Tere naam", Artist = "Udit narayan", Language = "Hindi", ArtistNationality = "India" };
var song2 = new Song { Title = "Big Dawgs", Artist = "Hanumankind", Language = "English", ArtistNationality = "India" };
var song3 = new Song { Title = "Despacito", Artist = "Luis Fonsi", Language = "Spanish", ArtistNationality = "Puerto Rico" };
var song4 = new Song { Title = "Dynamite", Artist = "BTS", Language = "Korean", ArtistNationality = "South Korea" };
var song5 = new Song { Title = "The Search", Artist = "NF", Language = "English", ArtistNationality = "USA" };
var song6 = new Song { Title = "Cheques", Artist = "Shubh", Language = "Punjabi", ArtistNationality = "Canada" };
var song7 = new Song { Title = "Tere ho ke rahege", Artist = "Arjit Singh", Language = "Hindi", ArtistNationality = "India" };
var song8 = new Song { Title = "Arz Kiya hai", Artist = "Anuv jain", Language = "Hindi", ArtistNationality = "India" };

var songs = new List<Song>();
songs.Add(song1);
songs.Add(song2);
songs.Add(song3);
songs.Add(song4);
songs.Add(song5);
songs.Add(song6);
songs.Add(song7);
songs.Add(song8);

foreach (var song in songs)
{
    Console.WriteLine($"{song.Title} by {song.Artist} {song.ArtistNationality} [{song.Language}]");
}

var byLanguage = songs.GroupBy(s => s.Language);

foreach (var group in byLanguage)
{
    Console.WriteLine($"{group.Key}: {group.Count()}");
    foreach (var song in group)
        Console.WriteLine($"  {song.Title} - {song.Artist}");
}

var byArtistNationality = songs.GroupBy(s => s.ArtistNationality);

foreach (var group in byArtistNationality)
{
    Console.WriteLine($"{group.Key}: {group.Count()}");
    foreach (var song in group)
        Console.WriteLine($"  {song.Title} - {song.Artist} - {song.ArtistNationality}");
}
class Song
{
    public string Title { get; set; } = "";
    public string Artist { get; set; } = "";
    public string Language { get; set; } = "";
    public string ArtistNationality { get; set; } = "";
}