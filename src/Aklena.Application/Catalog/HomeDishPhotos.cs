using Aklena.Application.Catalog.Dtos;

namespace Aklena.Application.Catalog;

/// <summary>A photo we may use when its photographer is named (D-71).</summary>
/// <param name="Url">The picture itself; saved as the dish's ImageUrl.</param>
/// <param name="License">"CC BY 2.0", "CC BY-SA 4.0", "CC0 1.0" or "Public domain". Never NC or ND.</param>
/// <param name="SourceUrl">The photo's own page, where the license can be checked.</param>
public record DishPhoto(string Url, string Creator, string License, string SourceUrl)
{
    public string LicenseUrl => License switch
    {
        "CC0 1.0" => "https://creativecommons.org/publicdomain/zero/1.0/",
        "Public domain" => "https://creativecommons.org/publicdomain/mark/1.0/",
        // "CC BY-SA 2.0" → .../licenses/by-sa/2.0/
        _ => $"https://creativecommons.org/licenses/{License["CC ".Length..].ToLowerInvariant().Replace(' ', '/')}/"
    };
}

/// <summary>
/// Open-license photos for <see cref="HomeDishes"/>, by dish key. Where no free photo of the Egyptian dish exists,
/// it is the closest dish that looks the same (e.g. stuffed quail for pigeon); the source page says which.
/// </summary>
public static class HomeDishPhotos
{
    public static readonly IReadOnlyDictionary<string, DishPhoto> ByDish = new Dictionary<string, DishPhoto>
    {
        ["home-mahshi-cabbage"] = new(
            "https://upload.wikimedia.org/wikipedia/commons/thumb/3/3f/Mahshi_koromb.jpg/960px-Mahshi_koromb.jpg",
            "Lockesdonkey", "CC BY-SA 4.0", "https://commons.wikimedia.org/wiki/File:Mahshi_koromb.jpg"),
        ["home-grape-leaves"] = new(
            "https://live.staticflickr.com/8733/17001876292_aab8b52b57_b.jpg",
            "lesya761", "CC BY-SA 2.0", "https://www.flickr.com/photos/128268906@N07/17001876292/"),
        ["home-mahshi-mixed"] = new(
            "https://upload.wikimedia.org/wikipedia/commons/thumb/e/ee/Gemista.jpg/960px-Gemista.jpg",
            "Badseed", "CC BY-SA 3.0", "https://commons.wikimedia.org/wiki/File:Gemista.jpg"),
        ["home-stuffed-pigeon"] = new(
            "https://live.staticflickr.com/2387/4508591331_9438595ae8_b.jpg",
            "Paul Keller", "CC BY 2.0", "https://www.flickr.com/photos/paulk/4508591331/"),
        ["home-mombar"] = new(
            "https://upload.wikimedia.org/wikipedia/commons/0/0b/Mombar.jpeg",
            "Mkevy", "CC BY-SA 4.0", "https://commons.wikimedia.org/wiki/File:Mombar.jpeg"),
        ["home-bamia"] = new(
            "https://upload.wikimedia.org/wikipedia/commons/thumb/b/b6/Du_bamia_avec_du_riz_en_f%C3%A9vrier_2022.jpg/960px-Du_bamia_avec_du_riz_en_f%C3%A9vrier_2022.jpg",
            "Benoît Prieur", "CC0 1.0", "https://commons.wikimedia.org/wiki/File:Du_bamia_avec_du_riz_en_f%C3%A9vrier_2022.jpg"),
        ["home-peas-carrots"] = new(
            "https://upload.wikimedia.org/wikipedia/commons/thumb/4/45/Etli_bezelye.jpg/960px-Etli_bezelye.jpg",
            "E4024", "CC BY-SA 4.0", "https://commons.wikimedia.org/wiki/File:Etli_bezelye.jpg"),
        ["home-white-beans"] = new(
            "https://upload.wikimedia.org/wikipedia/commons/thumb/4/4c/Kuru_fasulye_g%C3%BCve%C3%A7.jpg/960px-Kuru_fasulye_g%C3%BCve%C3%A7.jpg",
            "E4024", "CC BY-SA 4.0", "https://commons.wikimedia.org/wiki/File:Kuru_fasulye_g%C3%BCve%C3%A7.jpg"),
        ["home-black-eyed-peas"] = new(
            "https://upload.wikimedia.org/wikipedia/commons/thumb/f/fe/Lobia_Curry.JPG/960px-Lobia_Curry.JPG",
            "Miansari66", "CC0 1.0", "https://commons.wikimedia.org/wiki/File:Lobia_Curry.JPG"),
        ["home-spinach"] = new(
            "https://upload.wikimedia.org/wikipedia/commons/thumb/2/26/Spinach_stew%2C_Turkish_style.jpg/960px-Spinach_stew%2C_Turkish_style.jpg",
            "E4024", "CC BY-SA 4.0", "https://commons.wikimedia.org/wiki/File:Spinach_stew%2C_Turkish_style.jpg"),
        ["home-taro"] = new(
            "https://live.staticflickr.com/2473/3988518623_a04f4a563b_b.jpg",
            "@joefoodie", "CC BY 2.0", "https://www.flickr.com/photos/montage_man/3988518623/"),
        ["home-moussaka"] = new(
            "https://upload.wikimedia.org/wikipedia/commons/thumb/5/55/Musakka_1.jpg/960px-Musakka_1.jpg",
            "E4024", "CC BY-SA 4.0", "https://commons.wikimedia.org/wiki/File:Musakka_1.jpg"),
        ["home-bechamel-pasta"] = new(
            "https://upload.wikimedia.org/wikipedia/commons/thumb/1/16/Pastitsio_homemade.jpg/960px-Pastitsio_homemade.jpg",
            "Sam Bailey", "CC BY-SA 4.0", "https://commons.wikimedia.org/wiki/File:Pastitsio_homemade.jpg"),
        ["home-potato-chicken-tray"] = new(
            "https://live.staticflickr.com/5075/5869503166_401af06988_b.jpg",
            "nyaa_birdies_perch", "CC BY 2.0", "https://www.flickr.com/photos/birdies-perch/5869503166/"),
        ["home-roqaq"] = new(
            "https://upload.wikimedia.org/wikipedia/commons/thumb/3/3f/%D0%91%D1%83%D1%80%D0%B5%D0%BA_%D1%81%D0%BE_%D0%BC%D0%B5%D0%BB%D0%B5%D0%BD%D0%BE_%D0%BC%D0%B5%D1%81%D0%BE_%D0%B8_%D0%BF%D1%80%D0%B0%D0%B7.jpg/960px-%D0%91%D1%83%D1%80%D0%B5%D0%BA_%D1%81%D0%BE_%D0%BC%D0%B5%D0%BB%D0%B5%D0%BD%D0%BE_%D0%BC%D0%B5%D1%81%D0%BE_%D0%B8_%D0%BF%D1%80%D0%B0%D0%B7.jpg",
            "Gordana Adzieva", "CC BY 4.0", "https://commons.wikimedia.org/wiki/File:%D0%91%D1%83%D1%80%D0%B5%D0%BA_%D1%81%D0%BE_%D0%BC%D0%B5%D0%BB%D0%B5%D0%BD%D0%BE_%D0%BC%D0%B5%D1%81%D0%BE_%D0%B8_%D0%BF%D1%80%D0%B0%D0%B7.jpg"),
        ["home-hawawshi"] = new(
            "https://live.staticflickr.com/3741/10654069625_9664da1c4a_b.jpg",
            "Omranic", "CC BY-SA 2.0", "https://www.flickr.com/photos/omranic/10654069625/"),
        ["home-roz-meammar"] = new(
            "https://live.staticflickr.com/8290/7715635904_3862a7733d_b.jpg",
            "İnci Mercan", "CC BY-SA 2.0", "https://www.flickr.com/photos/53190938@N06/7715635904/"),
        ["home-grilled-kofta"] = new(
            "https://live.staticflickr.com/2300/2469954813_3e9fd9c940_b.jpg",
            "WordRidden", "CC BY 2.0", "https://www.flickr.com/photos/wordridden/2469954813/"),
        ["home-rice-kofta"] = new(
            "https://upload.wikimedia.org/wikipedia/commons/thumb/d/d7/Izmir_kofte_and_cac%C4%B1k.jpg/960px-Izmir_kofte_and_cac%C4%B1k.jpg",
            "E4024", "CC BY-SA 4.0", "https://commons.wikimedia.org/wiki/File:Izmir_kofte_and_cac%C4%B1k.jpg"),
        ["home-alexandrian-liver"] = new(
            "https://upload.wikimedia.org/wikipedia/commons/a/ac/Kebda_Iskandarani%28_Alexandria_Liver%29_sandowichs.jpg",
            "Dalia fathallah", "CC BY-SA 4.0", "https://commons.wikimedia.org/wiki/File:Kebda_Iskandarani%28_Alexandria_Liver%29_sandowichs.jpg"),
        ["home-chicken-pane"] = new(
            "https://live.staticflickr.com/7298/14104648841_81be5e3bab_b.jpg",
            "abhinaba", "CC BY 2.0", "https://www.flickr.com/photos/abhinaba/14104648841/"),
        ["home-oxtail"] = new(
            "https://live.staticflickr.com/70/196776046_3535e19bd6_b.jpg",
            "Kent Wang", "CC BY-SA 2.0", "https://www.flickr.com/photos/kentwang/196776046/"),
        ["home-beef-onions"] = new(
            "https://upload.wikimedia.org/wikipedia/commons/thumb/d/d8/20240503_Stifado_Restaurant_MeGusto_anagoria.jpg/960px-20240503_Stifado_Restaurant_MeGusto_anagoria.jpg",
            "Anagoria", "CC BY-SA 4.0", "https://commons.wikimedia.org/wiki/File:20240503_Stifado_Restaurant_MeGusto_anagoria.jpg"),
        ["home-sayadeya"] = new(
            "https://upload.wikimedia.org/wikipedia/commons/thumb/8/86/Fish_Sayadieh.jpg/960px-Fish_Sayadieh.jpg",
            "young shanahan", "CC BY 2.0", "https://commons.wikimedia.org/wiki/File:Fish_Sayadieh.jpg"),
        ["home-singari"] = new(
            "https://upload.wikimedia.org/wikipedia/commons/thumb/0/07/Masgouf.jpg/960px-Masgouf.jpg",
            "Hill93", "CC BY-SA 4.0", "https://commons.wikimedia.org/wiki/File:Masgouf.jpg"),
        ["home-lentil-soup"] = new(
            "https://upload.wikimedia.org/wikipedia/commons/thumb/0/03/Soup_with_a_piece_of_lemon_on_the_side.jpg/960px-Soup_with_a_piece_of_lemon_on_the_side.jpg",
            "E4024", "CC BY-SA 4.0", "https://commons.wikimedia.org/wiki/File:Soup_with_a_piece_of_lemon_on_the_side.jpg"),
        ["home-bissara"] = new(
            "https://upload.wikimedia.org/wikipedia/commons/thumb/4/42/Bissara_Moroccan_split_pea_and_fava_bean_soup.jpg/960px-Bissara_Moroccan_split_pea_and_fava_bean_soup.jpg",
            "Ruby Josephine Smith", "CC BY-SA 4.0", "https://commons.wikimedia.org/wiki/File:Bissara_Moroccan_split_pea_and_fava_bean_soup.jpg"),
        ["home-eggs-basterma"] = new(
            "https://upload.wikimedia.org/wikipedia/commons/thumb/c/ce/Pastirma_with_three_eggs.jpg/960px-Pastirma_with_three_eggs.jpg",
            "E4024", "CC BY-SA 4.0", "https://commons.wikimedia.org/wiki/File:Pastirma_with_three_eggs.jpg"),
        ["home-eggah"] = new(
            "https://live.staticflickr.com/65535/49429560788_0c3f130f89_b.jpg",
            "Rosmarie Voegtli", "CC BY 2.0", "https://www.flickr.com/photos/rvoegtli/49429560788/"),
        ["home-orzo-soup"] = new(
            "https://live.staticflickr.com/1054/4611350135_ec51d1d914_b.jpg",
            "TheCulinaryGeek", "CC BY 2.0", "https://www.flickr.com/photos/preppybyday/4611350135/"),
    };

    private static readonly Dictionary<string, DishPhoto> ByUrl = ByDish.Values.ToDictionary(p => p.Url);

    /// <summary>The credit to show with this photo; null when it is not one of ours.</summary>
    public static PhotoCreditDto? CreditFor(string? imageUrl) =>
        imageUrl is not null && ByUrl.TryGetValue(imageUrl, out var photo)
            ? new PhotoCreditDto(photo.Creator, photo.SourceUrl, photo.License, photo.LicenseUrl)
            : null;
}
