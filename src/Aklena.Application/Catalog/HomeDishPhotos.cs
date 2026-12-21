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
/// Open-license photos for <see cref="HomeDishes"/>, by dish key. Where no free photo of the dish exists,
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
        ["home-green-beans-with-beef"] = new(
            "https://thumb.wikimedia.org/wikipedia/commons/thumb/6/64/Braised_Wax_Beans_in_bowl%2C_Baton_Rouge.jpg/960px-Braised_Wax_Beans_in_bowl%2C_Baton_Rouge.jpg",
            "Paul Lowry", "CC BY 4.0", "https://commons.wikimedia.org/wiki/File:Braised_Wax_Beans_in_bowl,_Baton_Rouge.jpg"),
        ["home-torly"] = new(
            "https://thumb.wikimedia.org/wikipedia/commons/thumb/f/fa/Details_of_a_t%C3%BCrl%C3%BC.jpg/960px-Details_of_a_t%C3%BCrl%C3%BC.jpg",
            "E4024", "CC BY-SA 4.0", "https://commons.wikimedia.org/wiki/File:Details_of_a_t%C3%BCrl%C3%BC.jpg"),
        ["home-eggplant-moussaka"] = new(
            "https://thumb.wikimedia.org/wikipedia/commons/thumb/f/fc/Musakka.jpg/960px-Musakka.jpg",
            "E4024", "CC BY-SA 4.0", "https://commons.wikimedia.org/wiki/File:Musakka.jpg"),
        ["home-stuffed-zucchini"] = new(
            "https://thumb.wikimedia.org/wikipedia/commons/thumb/f/f5/Stuffed_zucchini_%2812854173545%29.jpg/960px-Stuffed_zucchini_%2812854173545%29.jpg",
            "Luca Nebuloni from Milan, Italy", "CC BY 2.0", "https://commons.wikimedia.org/wiki/File:Stuffed_zucchini_(12854173545).jpg"),
        ["home-stuffed-eggplant"] = new(
            "https://thumb.wikimedia.org/wikipedia/commons/thumb/1/15/Mahshi.jpg/960px-Mahshi.jpg",
            "Aseel zm", "CC BY-SA 4.0", "https://commons.wikimedia.org/wiki/File:Mahshi.jpg"),
        ["home-stuffed-peppers"] = new(
            "https://thumb.wikimedia.org/wikipedia/commons/thumb/0/03/Gef%C3%BCllte_Paprika_Nahansicht_2026.jpg/960px-Gef%C3%BCllte_Paprika_Nahansicht_2026.jpg",
            "Alice Wiegand", "CC BY-SA 4.0", "https://commons.wikimedia.org/wiki/File:Gef%C3%BCllte_Paprika_Nahansicht_2026.jpg"),
        ["home-stuffed-tomatoes"] = new(
            "https://thumb.wikimedia.org/wikipedia/commons/thumb/6/6d/Tomates_farcies_maison_de_Mina_Biennier.jpg/960px-Tomates_farcies_maison_de_Mina_Biennier.jpg",
            "Mina Biennier", "CC BY-SA 4.0", "https://commons.wikimedia.org/wiki/File:Tomates_farcies_maison_de_Mina_Biennier.jpg"),
        ["home-beef-and-onion-stew"] = new(
            "https://thumb.wikimedia.org/wikipedia/commons/thumb/b/bd/Guiso_de_carne_o_estofado_de_res.jpg/960px-Guiso_de_carne_o_estofado_de_res.jpg",
            "PapiPijuan", "CC BY-SA 4.0", "https://commons.wikimedia.org/wiki/File:Guiso_de_carne_o_estofado_de_res.jpg"),
        ["home-kebab-and-kofta-skewers"] = new(
            "https://thumb.wikimedia.org/wikipedia/commons/thumb/2/29/Oroklini%2C_Cyprus%2C_hanging_meat_skewers.jpg/960px-Oroklini%2C_Cyprus%2C_hanging_meat_skewers.jpg",
            "Gerda Arendt", "CC0 1.0", "https://commons.wikimedia.org/wiki/File:Oroklini,_Cyprus,_hanging_meat_skewers.jpg"),
        ["home-grilled-chicken"] = new(
            "https://thumb.wikimedia.org/wikipedia/commons/thumb/2/2f/Grilled_Chicken_Thigh_at_2026_BIFC_20260905151916.jpg/960px-Grilled_Chicken_Thigh_at_2026_BIFC_20260905151916.jpg",
            "TurnOnTheNight", "CC BY-SA 4.0", "https://commons.wikimedia.org/wiki/File:Grilled_Chicken_Thigh_at_2026_BIFC_20260905151916.jpg"),
        ["home-golden-roasted-chicken"] = new(
            "https://thumb.wikimedia.org/wikipedia/commons/thumb/b/b3/Pollo_asado_a_la_parrilla_con_le%C3%B1a.jpg/960px-Pollo_asado_a_la_parrilla_con_le%C3%B1a.jpg",
            "Horacio Cambeiro", "CC BY-SA 3.0", "https://commons.wikimedia.org/wiki/File:Pollo_asado_a_la_parrilla_con_le%C3%B1a.jpg"),
        ["home-chicken-fajitas"] = new(
            "https://thumb.wikimedia.org/wikipedia/commons/thumb/9/91/Fajitas_texanas_de_carne.jpg/960px-Fajitas_texanas_de_carne.jpg",
            "Horacio Cambeiro", "CC BY-SA 4.0", "https://commons.wikimedia.org/wiki/File:Fajitas_texanas_de_carne.jpg"),
        ["home-chicken-cordon-bleu"] = new(
            "https://thumb.wikimedia.org/wikipedia/commons/thumb/b/bc/Chicken_Cordon_Bleu%2C_Dec_2025.jpg/960px-Chicken_Cordon_Bleu%2C_Dec_2025.jpg",
            "Ralff Nestor Nacor", "CC BY-SA 4.0", "https://commons.wikimedia.org/wiki/File:Chicken_Cordon_Bleu,_Dec_2025.jpg"),
        ["home-dawood-basha"] = new(
            "https://thumb.wikimedia.org/wikipedia/commons/thumb/4/4d/Liat_Portal_for_Foodie_Disorder_-_Meatballs_in_tomato_sauce.jpg/960px-Liat_Portal_for_Foodie_Disorder_-_Meatballs_in_tomato_sauce.jpg",
            "HaJunkiyada", "CC BY-SA 4.0", "https://commons.wikimedia.org/wiki/File:Liat_Portal_for_Foodie_Disorder_-_Meatballs_in_tomato_sauce.jpg"),
        ["home-grilled-pigeon"] = new(
            "https://thumb.wikimedia.org/wikipedia/commons/thumb/2/2a/A_Grilled_pigeon_at_Ristorante.jpg/960px-A_Grilled_pigeon_at_Ristorante.jpg",
            "Peachyeung316", "CC BY-SA 4.0", "https://commons.wikimedia.org/wiki/File:A_Grilled_pigeon_at_Ristorante.jpg"),
        ["home-orzo-and-beef-casserole"] = new(
            "https://thumb.wikimedia.org/wikipedia/commons/thumb/c/c2/DSC_0164_%CE%93%CE%B9%CE%BF%CF%85%CE%B2%CE%AD%CF%84%CF%83%CE%B9.jpg/960px-DSC_0164_%CE%93%CE%B9%CE%BF%CF%85%CE%B2%CE%AD%CF%84%CF%83%CE%B9.jpg",
            "Αλεξανδρής Αλέξης", "CC BY-SA 4.0", "https://commons.wikimedia.org/wiki/File:DSC_0164_%CE%93%CE%B9%CE%BF%CF%85%CE%B2%CE%AD%CF%84%CF%83%CE%B9.jpg"),
        ["home-butterfly-fried-shrimp"] = new(
            "https://thumb.wikimedia.org/wikipedia/commons/thumb/e/e6/Shrimp_%26_Chips_%283457809211%29.jpg/960px-Shrimp_%26_Chips_%283457809211%29.jpg",
            "Mack Male from Edmonton, AB, Canada", "CC BY-SA 2.0", "https://commons.wikimedia.org/wiki/File:Shrimp_%26_Chips_(3457809211).jpg"),
        ["home-pasta-with-shrimp-and-fish"] = new(
            "https://thumb.wikimedia.org/wikipedia/commons/thumb/6/63/%D0%A8%D0%BF%D0%B0%D0%B3%D0%B5%D1%82%D0%B8_%D1%81%D0%BE_%D0%BC%D0%BE%D1%80%D1%81%D0%BA%D0%B8_%D0%BF%D0%BB%D0%BE%D0%B4%D0%BE%D0%B2%D0%B8.jpg/960px-%D0%A8%D0%BF%D0%B0%D0%B3%D0%B5%D1%82%D0%B8_%D1%81%D0%BE_%D0%BC%D0%BE%D1%80%D1%81%D0%BA%D0%B8_%D0%BF%D0%BB%D0%BE%D0%B4%D0%BE%D0%B2%D0%B8.jpg",
            "Viktorija N. Ivanov", "CC BY-SA 4.0", "https://commons.wikimedia.org/wiki/File:%D0%A8%D0%BF%D0%B0%D0%B3%D0%B5%D1%82%D0%B8_%D1%81%D0%BE_%D0%BC%D0%BE%D1%80%D1%81%D0%BA%D0%B8_%D0%BF%D0%BB%D0%BE%D0%B4%D0%BE%D0%B2%D0%B8.jpg"),
        ["home-grilled-fish"] = new(
            "https://thumb.wikimedia.org/wikipedia/commons/thumb/d/d4/Grilled_fish_with_vegetables_and_lemon.jpg/960px-Grilled_fish_with_vegetables_and_lemon.jpg",
            "Luca.favorido", "CC BY-SA 4.0", "https://commons.wikimedia.org/wiki/File:Grilled_fish_with_vegetables_and_lemon.jpg"),
        ["home-fish-fillet-and-potato-bake-with-white-sauce"] = new(
            "https://thumb.wikimedia.org/wikipedia/commons/thumb/6/65/Bill%27s_Fish_Pie_-_Bill%27s%2C_Lewes_2026-07-03.jpg/960px-Bill%27s_Fish_Pie_-_Bill%27s%2C_Lewes_2026-07-03.jpg",
            "Andy Li", "CC0 1.0", "https://commons.wikimedia.org/wiki/File:Bill%27s_Fish_Pie_-_Bill%27s,_Lewes_2026-07-03.jpg"),
        ["home-fried-tilapia"] = new(
            "https://thumb.wikimedia.org/wikipedia/commons/thumb/0/03/Liat_Portal_for_Foodie_Disorder_-_Fried_Tilapia_with_Roasted_Potatoes_and_Onions.jpg/960px-Liat_Portal_for_Foodie_Disorder_-_Fried_Tilapia_with_Roasted_Potatoes_and_Onions.jpg",
            "HaJunkiyada", "CC BY-SA 4.0", "https://commons.wikimedia.org/wiki/File:Liat_Portal_for_Foodie_Disorder_-_Fried_Tilapia_with_Roasted_Potatoes_and_Onions.jpg"),
        ["home-bran-coated-grilled-fish"] = new(
            "https://thumb.wikimedia.org/wikipedia/commons/thumb/e/e6/Villa_de_Mazo%2C_La_Palma%2C_Fish_platter.jpg/960px-Villa_de_Mazo%2C_La_Palma%2C_Fish_platter.jpg",
            "Gerda Arendt", "CC0 1.0", "https://commons.wikimedia.org/wiki/File:Villa_de_Mazo,_La_Palma,_Fish_platter.jpg"),
        ["home-shrimp-tagen"] = new(
            "https://thumb.wikimedia.org/wikipedia/commons/thumb/2/25/Prawn_saganaki.jpg/960px-Prawn_saganaki.jpg",
            "Bedinek", "CC0 1.0", "https://commons.wikimedia.org/wiki/File:Prawn_saganaki.jpg"),
        ["home-garlic-lemon-shrimp"] = new(
            "https://thumb.wikimedia.org/wikipedia/commons/thumb/2/2b/Binhui_-_gambes_a_l%27all_%2819598%29.jpg/960px-Binhui_-_gambes_a_l%27all_%2819598%29.jpg",
            "Francesc Fort", "CC BY-SA 4.0", "https://commons.wikimedia.org/wiki/File:Binhui_-_gambes_a_l%27all_(19598).jpg"),
        ["home-rice-with-chicken-livers-and-gizzards"] = new(
            "https://thumb.wikimedia.org/wikipedia/commons/thumb/9/95/Liat_Portal_for_Foodie_Disorder_-_Chicken_Liver_with_Chestnuts_and_Rice.jpg/960px-Liat_Portal_for_Foodie_Disorder_-_Chicken_Liver_with_Chestnuts_and_Rice.jpg",
            "HaJunkiyada", "CC BY-SA 4.0", "https://commons.wikimedia.org/wiki/File:Liat_Portal_for_Foodie_Disorder_-_Chicken_Liver_with_Chestnuts_and_Rice.jpg"),
        ["home-macaroni-with-tomato-sauce"] = new(
            "https://thumb.wikimedia.org/wikipedia/commons/thumb/8/8a/A_bowl_of_home-cooked_elbow_macaroni_in_Syria_December_2025.jpg/960px-A_bowl_of_home-cooked_elbow_macaroni_in_Syria_December_2025.jpg",
            "Hayan Alhasan", "CC BY-SA 4.0", "https://commons.wikimedia.org/wiki/File:A_bowl_of_home-cooked_elbow_macaroni_in_Syria_December_2025.jpg"),
        ["home-macaroni-with-minced-beef-sauce"] = new(
            "https://thumb.wikimedia.org/wikipedia/commons/thumb/c/c3/Paccheri_ragu.jpg/960px-Paccheri_ragu.jpg",
            "Fitzhenrymort", "CC BY-SA 4.0", "https://commons.wikimedia.org/wiki/File:Paccheri_ragu.jpg"),
        ["home-macaroni-in-white-sauce"] = new(
            "https://thumb.wikimedia.org/wikipedia/commons/thumb/c/c2/Mario%27s_fettuccine_alfredo.jpg/960px-Mario%27s_fettuccine_alfredo.jpg",
            "Brooks patty", "CC BY-SA 4.0", "https://commons.wikimedia.org/wiki/File:Mario%27s_fettuccine_alfredo.jpg"),
        ["home-negresco"] = new(
            "https://thumb.wikimedia.org/wikipedia/commons/thumb/f/fa/Pasta_al_forno.jpg/960px-Pasta_al_forno.jpg",
            "Marica Massaro", "CC BY-SA 4.0", "https://commons.wikimedia.org/wiki/File:Pasta_al_forno.jpg"),
        ["home-creamy-seafood-soup"] = new(
            "https://thumb.wikimedia.org/wikipedia/commons/thumb/8/8b/Crema_de_marisco%2C_Espa%C3%B1a.jpg/960px-Crema_de_marisco%2C_Espa%C3%B1a.jpg",
            "Juan Emilio Prades Bel", "CC BY 4.0", "https://commons.wikimedia.org/wiki/File:Crema_de_marisco,_Espa%C3%B1a.jpg"),
        ["home-cream-of-mushroom-soup"] = new(
            "https://thumb.wikimedia.org/wikipedia/commons/thumb/e/e9/Mushroom_soup_at_a_sittning.jpg/960px-Mushroom_soup_at_a_sittning.jpg",
            "JIP", "CC BY-SA 4.0", "https://commons.wikimedia.org/wiki/File:Mushroom_soup_at_a_sittning.jpg"),
        ["home-cream-of-chicken-soup"] = new(
            "https://thumb.wikimedia.org/wikipedia/commons/thumb/7/7e/Cream_chicken_soup_in_Hong_Kong.jpg/960px-Cream_chicken_soup_in_Hong_Kong.jpg",
            "Peachyeung316", "CC BY-SA 4.0", "https://commons.wikimedia.org/wiki/File:Cream_chicken_soup_in_Hong_Kong.jpg"),
        ["home-tomato-soup"] = new(
            "https://thumb.wikimedia.org/wikipedia/commons/thumb/0/0d/Tomato_soup_%28One_Walnut%29.jpg/960px-Tomato_soup_%28One_Walnut%29.jpg",
            "stu_spivack", "CC BY-SA 2.0", "https://commons.wikimedia.org/wiki/File:Tomato_soup_(One_Walnut).jpg"),
        ["home-alexandrian-ful"] = new(
            "https://thumb.wikimedia.org/wikipedia/commons/thumb/c/c1/Ful_medames_%28cropped%29.jpg/960px-Ful_medames_%28cropped%29.jpg",
            "Zachbe at en.wikipedia", "CC BY-SA 3.0", "https://commons.wikimedia.org/wiki/File:Ful_medames_(cropped).jpg"),
        ["home-plain-omelette"] = new(
            "https://thumb.wikimedia.org/wikipedia/commons/thumb/d/d0/Omelette_casero_con_queso_derretido_y_piment%C3%B3n.jpg/960px-Omelette_casero_con_queso_derretido_y_piment%C3%B3n.jpg",
            "Horacio Cambeiro", "CC BY-SA 3.0", "https://commons.wikimedia.org/wiki/File:Omelette_casero_con_queso_derretido_y_piment%C3%B3n.jpg"),
        ["home-mashed-potatoes"] = new(
            "https://thumb.wikimedia.org/wikipedia/commons/thumb/9/99/Pieczony_%C5%82oso%C5%9B_z_ziemniakami_i_sur%C3%B3wk%C4%85.-_06.11.2026.jpg/960px-Pieczony_%C5%82oso%C5%9B_z_ziemniakami_i_sur%C3%B3wk%C4%85.-_06.11.2026.jpg",
            "Aw58", "CC BY 4.0", "https://commons.wikimedia.org/wiki/File:Pieczony_%C5%82oso%C5%9B_z_ziemniakami_i_sur%C3%B3wk%C4%85.-_06.11.2026.jpg"),
        ["home-stuffed-taameya"] = new(
            "https://thumb.wikimedia.org/wikipedia/commons/thumb/2/26/%D0%A4%D0%B0%D0%BB%D0%B0%D1%84%D0%B5%D0%BB_%2802%29.jpg/960px-%D0%A4%D0%B0%D0%BB%D0%B0%D1%84%D0%B5%D0%BB_%2802%29.jpg",
            "MartinSamarov", "CC BY 4.0", "https://commons.wikimedia.org/wiki/File:%D0%A4%D0%B0%D0%BB%D0%B0%D1%84%D0%B5%D0%BB_(02).jpg"),
        ["home-luncheon-and-cheese-toast"] = new(
            "https://thumb.wikimedia.org/wikipedia/commons/thumb/8/8b/20260117_Sandwich_in_Moscow_%2826222%29.jpg/960px-20260117_Sandwich_in_Moscow_%2826222%29.jpg",
            "Sergey A.", "CC BY 4.0", "https://commons.wikimedia.org/wiki/File:20260117_Sandwich_in_Moscow_(26222).jpg"),
        ["home-homemade-pizza"] = new(
            "https://thumb.wikimedia.org/wikipedia/commons/thumb/7/7b/Pizza_Margherita_-_San_Francisco%2C_CA.jpg/960px-Pizza_Margherita_-_San_Francisco%2C_CA.jpg",
            "Daderot", "CC0 1.0", "https://commons.wikimedia.org/wiki/File:Pizza_Margherita_-_San_Francisco,_CA.jpg"),
        ["home-homemade-beef-burger"] = new(
            "https://thumb.wikimedia.org/wikipedia/commons/thumb/f/f7/Argentine_homemade_hamburger_with_lettuce%2C_tomato_and_cheese.jpg/960px-Argentine_homemade_hamburger_with_lettuce%2C_tomato_and_cheese.jpg",
            "Horacio Cambeiro", "CC BY-SA 3.0", "https://commons.wikimedia.org/wiki/File:Argentine_homemade_hamburger_with_lettuce,_tomato_and_cheese.jpg"),
        ["home-fatta-with-beef-trotters"] = new(
            "https://thumb.wikimedia.org/wikipedia/commons/thumb/4/47/Egyptian_Fattah.jpg/960px-Egyptian_Fattah.jpg",
            "Oh127", "CC BY-SA 4.0", "https://commons.wikimedia.org/wiki/File:Egyptian_Fattah.jpg"),
        ["home-cauliflower-in-tomato-sauce"] = new(
            "https://live.staticflickr.com/2804/4464900570_2a20321049_b.jpg",
            "F_A", "CC BY 2.0", "https://www.flickr.com/photos/seelensturm/4464900570/"),
        ["home-zucchini-with-minced-beef"] = new(
            "https://thumb.wikimedia.org/wikipedia/commons/thumb/f/f1/Rijst_met_courgette%2C_tomaten_en_gehakt_2025.jpg/960px-Rijst_met_courgette%2C_tomaten_en_gehakt_2025.jpg",
            "JopkeB", "CC BY-SA 4.0", "https://commons.wikimedia.org/wiki/File:Rijst_met_courgette,_tomaten_en_gehakt_2025.jpg"),
        ["home-sauteed-mixed-vegetables"] = new(
            "https://live.staticflickr.com/6056/6362197543_d6a4d9cc50_z.jpg",
            "motiqua", "CC BY 2.0", "https://www.flickr.com/photos/motiqua/6362197543/"),
        ["home-beef-and-vegetable-tray-bake"] = new(
            "https://live.staticflickr.com/8431/29581646736_c9850e0ec2_b.jpg",
            "goblinbox_(queen_of_ad_hoc_bento)", "CC BY 2.0", "https://www.flickr.com/photos/goblinbox/29581646736/"),
        ["home-grilled-beef"] = new(
            "https://live.staticflickr.com/4274/35009092210_7d84f433f0_b.jpg",
            "yoppy", "CC BY 2.0", "https://www.flickr.com/photos/spilt-milk/35009092210/"),
        ["home-alexandrian-sausage"] = new(
            "https://live.staticflickr.com/65535/47047051044_d91c127168_b.jpg",
            "Cayobo", "CC BY 2.0", "https://www.flickr.com/photos/cayobo/47047051044/"),
        ["home-sausage-in-tomato-sauce"] = new(
            "https://live.staticflickr.com/65535/55535574282_3a99fca9ec_b.jpg",
            "Choo Yut Shing", "Public domain", "https://www.flickr.com/photos/25802865@N08/55535574282/"),
        ["home-chicken-with-cream-and-mushrooms"] = new(
            "https://live.staticflickr.com/5221/5622437909_4800fb54b0_b.jpg",
            "jeffreyw", "CC BY 2.0", "https://www.flickr.com/photos/jeffreyww/5622437909/"),
        ["home-beef-liver-with-onions-and-peppers"] = new(
            "https://live.staticflickr.com/7277/7113635785_780dacb041_b.jpg",
            "Gloria Cabada-Leman", "CC BY 2.0", "https://www.flickr.com/photos/67238971@N04/7113635785/"),
        ["home-fried-fish-and-shrimp"] = new(
            "https://live.staticflickr.com/8616/16314205622_20da131593_b.jpg",
            "Benson Kua", "CC BY-SA 2.0", "https://www.flickr.com/photos/bensonkua/16314205622/"),
        ["home-breaded-fried-fish-fillet"] = new(
            "https://live.staticflickr.com/65535/54649116635_3ee01da710_b.jpg",
            "Marco Verch", "CC BY 4.0", "https://www.flickr.com/photos/wuestenigel/54649116635/"),
        ["home-fish-in-tahini-sauce"] = new(
            "https://live.staticflickr.com/2016/4508295323_a953d848af_b.jpg",
            "Paul Keller", "CC BY 2.0", "https://www.flickr.com/photos/paulk/4508295323/"),
        ["home-grilled-shrimp"] = new(
            "https://live.staticflickr.com/6204/6094772441_5af9bc911c_b.jpg",
            "whologwhy", "CC BY 2.0", "https://www.flickr.com/photos/hulagway/6094772441/"),
        ["home-seafood-tagen-in-white-sauce"] = new(
            "https://live.staticflickr.com/45/149232430_391569d131_z.jpg",
            "Hajime NAKANO", "CC BY 2.0", "https://www.flickr.com/photos/jetalone/149232430/"),
        ["home-shrimp-sayadeya-rice"] = new(
            "https://live.staticflickr.com/8478/8282037396_a614f04809_b.jpg",
            "jeffreyw", "CC BY 2.0", "https://www.flickr.com/photos/jeffreyww/8282037396/"),
        ["home-rice-with-nuts-raisins-and-liver"] = new(
            "https://thumb.wikimedia.org/wikipedia/commons/thumb/a/a3/Morasa_Pol%C3%B3_-_Maria_Stile.JPG/960px-Morasa_Pol%C3%B3_-_Maria_Stile.JPG",
            "Tamorlan", "CC BY-SA 3.0", "https://commons.wikimedia.org/wiki/File:Morasa_Pol%C3%B3_-_Maria_Stile.JPG"),
        ["home-rice-with-peas-and-carrots"] = new(
            "https://thumb.wikimedia.org/wikipedia/commons/thumb/f/f9/Vegetable_fried_rice_with_green_peas_and_carrots.jpg/960px-Vegetable_fried_rice_with_green_peas_and_carrots.jpg",
            "Gkm563", "CC0 1.0", "https://commons.wikimedia.org/wiki/File:Vegetable_fried_rice_with_green_peas_and_carrots.jpg"),
        ["home-feteer-with-minced-beef"] = new(
            "https://live.staticflickr.com/4072/4692332410_e3af12965d_b.jpg",
            "@joefoodie", "CC BY 2.0", "https://www.flickr.com/photos/montage_man/4692332410/"),
        ["home-macaroni-with-sausage"] = new(
            "https://live.staticflickr.com/2167/5822622442_c4fbe6aa7a_b.jpg",
            "Roland Tanglao", "CC BY 2.0", "https://www.flickr.com/photos/roland/5822622442/"),
        ["home-phyllo-pie-with-minced-beef"] = new(
            "https://thumb.wikimedia.org/wikipedia/commons/thumb/8/8e/%D0%91%D1%83%D1%80%D0%B5%D0%BA_%D1%81%D0%BE_%D0%BC%D0%B5%D1%81%D0%BE.jpg/960px-%D0%91%D1%83%D1%80%D0%B5%D0%BA_%D1%81%D0%BE_%D0%BC%D0%B5%D1%81%D0%BE.jpg",
            "Чакаровска", "CC BY-SA 4.0", "https://commons.wikimedia.org/wiki/File:%D0%91%D1%83%D1%80%D0%B5%D0%BA_%D1%81%D0%BE_%D0%BC%D0%B5%D1%81%D0%BE.jpg"),
        ["home-cheese-phyllo-pie"] = new(
            "https://live.staticflickr.com/4001/4304237556_672f7e0968_b.jpg",
            "F_A", "CC BY 2.0", "https://www.flickr.com/photos/seelensturm/4304237556/"),
        ["home-vegetable-soup"] = new(
            "https://live.staticflickr.com/7366/16533793876_879ae127c3_b.jpg",
            "Ann", "CC BY 2.0", "https://www.flickr.com/photos/picturesbyann/16533793876/"),
        ["home-beef-trotter-soup"] = new(
            "https://live.staticflickr.com/144/333007304_186ef2e8e0_b.jpg",
            "Charles Haynes", "CC BY-SA 2.0", "https://www.flickr.com/photos/haynes/333007304/"),
        ["home-pigeon-soup"] = new(
            "https://live.staticflickr.com/4108/5182372944_de49bb6792_b.jpg",
            "surtr", "CC BY-SA 2.0", "https://www.flickr.com/photos/surtr/5182372944/"),
        ["home-ful-with-eggs"] = new(
            "https://live.staticflickr.com/3934/33531192540_3816c7bc57_b.jpg",
            "goblinbox_(queen_of_ad_hoc_bento)", "CC BY 2.0", "https://www.flickr.com/photos/goblinbox/33531192540/"),
        ["home-potatoes-with-eggs"] = new(
            "https://live.staticflickr.com/65535/50870753176_132c6bf6a3_b.jpg",
            "Vera Ferrón", "CC BY-SA 2.0", "https://www.flickr.com/photos/verafevi/50870753176/"),
        ["home-fried-cheese"] = new(
            "https://live.staticflickr.com/65535/52403565850_9df839af09_b.jpg",
            "Sarah Stierch", "CC BY 2.0", "https://www.flickr.com/photos/sarahvain/52403565850/"),
        ["home-baladi-bread-with-cheese-and-tomato"] = new(
            "https://live.staticflickr.com/2140/2203387628_0050b67dbe_b.jpg",
            "Alpha", "CC BY-SA 2.0", "https://www.flickr.com/photos/avlxyz/2203387628/"),
        ["home-fried-cauliflower"] = new(
            "https://live.staticflickr.com/4740/39624048694_90b04940d0_b.jpg",
            "Abi Begum", "CC BY 2.0", "https://www.flickr.com/photos/141776778@N02/39624048694/"),
        ["home-sausage-hawawshi"] = new(
            "https://live.staticflickr.com/3767/10654085435_c8979546e6_b.jpg",
            "Abdelrahman Omran", "CC BY-SA 2.0", "https://www.flickr.com/photos/omranic/10654085435/"),
        ["home-potato-tray-with-meatballs"] = new(
            "https://live.staticflickr.com/6228/6294525994_216ce85518_b.jpg",
            "topsyntages.gr", "CC BY-SA 2.0", "https://www.flickr.com/photos/47943919@N07/6294525994/"),
        ["home-potato-tray-with-beef"] = new(
            "https://live.staticflickr.com/7244/7167690546_93d4b70336_b.jpg",
            "Tony Alter", "CC BY 2.0", "https://www.flickr.com/photos/78428166@N00/7167690546/"),
        ["home-grape-leaves-with-beef-trotters"] = new(
            "https://upload.wikimedia.org/wikipedia/commons/thumb/8/82/Lebanese_Stuffed_Grapevine_Leaves_Waraq_%27Inab_Dolma_Newton_Massachusetts.jpg/960px-Lebanese_Stuffed_Grapevine_Leaves_Waraq_%27Inab_Dolma_Newton_Massachusetts.jpg",
            "EgorovaSvetlana", "CC BY-SA 4.0", "https://commons.wikimedia.org/wiki/File:Lebanese_Stuffed_Grapevine_Leaves_Waraq_%27Inab_Dolma_Newton_Massachusetts.jpg"),
        ["home-molokhia-with-rabbit"] = new(
            "https://upload.wikimedia.org/wikipedia/commons/thumb/9/96/Molokheya_hi_res.JPG/960px-Molokheya_hi_res.JPG",
            "Yosi I", "CC BY 2.5", "https://commons.wikimedia.org/wiki/File:Molokheya_hi_res.JPG"),
        ["home-molokhia-with-shrimp"] = new(
            "https://upload.wikimedia.org/wikipedia/commons/thumb/7/72/Molokheya_Egypt%2C_2012.JPG/960px-Molokheya_Egypt%2C_2012.JPG",
            "Habib M'henni", "CC BY-SA 3.0", "https://commons.wikimedia.org/wiki/File:Molokheya_Egypt,_2012.JPG"),
        ["home-mazalika"] = new(
            "https://upload.wikimedia.org/wikipedia/commons/thumb/f/f9/Stir-fried_Chicken_Liver_and_Gizzard_-_Howrah_2015-04-19_8205.JPG/960px-Stir-fried_Chicken_Liver_and_Gizzard_-_Howrah_2015-04-19_8205.JPG",
            "Biswarup Ganguly", "CC BY 3.0", "https://commons.wikimedia.org/wiki/File:Stir-fried_Chicken_Liver_and_Gizzard_-_Howrah_2015-04-19_8205.JPG"),
        ["home-duck-with-onion-stuffing"] = new(
            "https://live.staticflickr.com/3220/2952714080_e105f210e3_b.jpg",
            "John Blyberg", "CC BY 2.0", "https://www.flickr.com/photos/36813960@N00/2952714080/"),
        ["home-duck-with-orange"] = new(
            "https://live.staticflickr.com/7016/6522645187_67e1f0f741_b.jpg",
            "Roger W", "CC BY-SA 2.0", "https://www.flickr.com/photos/24736216@N07/6522645187/"),
        ["home-buftek"] = new(
            "https://upload.wikimedia.org/wikipedia/commons/thumb/a/a5/Milanesa_plated_with_lemon_slices_and_french_fries_%28in_Buenos_Aires%2C_Argentina%29.jpg/960px-Milanesa_plated_with_lemon_slices_and_french_fries_%28in_Buenos_Aires%2C_Argentina%29.jpg",
            "Ben Tavener", "CC BY 2.0", "https://commons.wikimedia.org/wiki/File:Milanesa_plated_with_lemon_slices_and_french_fries_(in_Buenos_Aires,_Argentina).jpg"),
        ["home-tarb"] = new(
            "https://live.staticflickr.com/8335/8092392576_61d7971796_b.jpg",
            "jules", "CC BY 2.0", "https://www.flickr.com/photos/58367355@N00/8092392576/"),
        ["home-grilled-fish-fillet"] = new(
            "https://upload.wikimedia.org/wikipedia/commons/thumb/1/10/Lemon_Butter_Herb_Grilled_Fish_Fillet_with_Herbed_Rice%2C_Vegetables%2C_and_Garlic_Toast.jpg/960px-Lemon_Butter_Herb_Grilled_Fish_Fillet_with_Herbed_Rice%2C_Vegetables%2C_and_Garlic_Toast.jpg",
            "Compassfoodie", "CC BY-SA 4.0", "https://commons.wikimedia.org/wiki/File:Lemon_Butter_Herb_Grilled_Fish_Fillet_with_Herbed_Rice,_Vegetables,_and_Garlic_Toast.jpg"),
        ["home-meat-in-paper"] = new(
            "https://upload.wikimedia.org/wikipedia/commons/thumb/2/26/Kleftiko_con_verdure_e_feta.jpg/960px-Kleftiko_con_verdure_e_feta.jpg",
            "boboseiptu", "CC BY-SA 4.0", "https://commons.wikimedia.org/wiki/File:Kleftiko_con_verdure_e_feta.jpg"),
        ["home-zucchini-bechamel"] = new(
            "https://upload.wikimedia.org/wikipedia/commons/thumb/9/9b/MussakasMeKolokithakiaKePatates.jpg/960px-MussakasMeKolokithakiaKePatates.jpg",
            "Robert Kindermann", "CC BY-SA 2.5", "https://commons.wikimedia.org/wiki/File:MussakasMeKolokithakiaKePatates.jpg"),
        ["home-cream-of-artichoke-soup"] = new(
            "https://upload.wikimedia.org/wikipedia/commons/thumb/6/64/Cream_of_artichoke.jpg/960px-Cream_of_artichoke.jpg",
            "E4024", "CC BY-SA 4.0", "https://commons.wikimedia.org/wiki/File:Cream_of_artichoke.jpg"),
        ["home-stuffed-quail"] = new(
            "https://live.staticflickr.com/5784/24101983866_72eb086977_b.jpg",
            "Jérôme Decq", "CC BY 2.0", "https://www.flickr.com/photos/lesphotosdejerome/24101983866/"),
        ["home-onion-soup"] = new(
            "https://live.staticflickr.com/6127/6032219165_dc0f9632fc_b.jpg",
            "David Blaikie", "CC BY 2.0", "https://www.flickr.com/photos/nikonvscanon/6032219165/"),
        ["home-cuttlefish-tagine"] = new(
            "https://upload.wikimedia.org/wikipedia/commons/thumb/c/c1/Sepia_con_cebolla%2C_gastronom%C3%ADa_de_Benicarl%C3%B3_%28Espa%C3%B1a%29.jpg/960px-Sepia_con_cebolla%2C_gastronom%C3%ADa_de_Benicarl%C3%B3_%28Espa%C3%B1a%29.jpg",
            "Juan Emilio Prades Bel", "CC BY 4.0", "https://commons.wikimedia.org/wiki/File:Sepia_con_cebolla,_gastronom%C3%ADa_de_Benicarl%C3%B3_(Espa%C3%B1a).jpg"),
        ["home-calamari-tagine"] = new(
            "https://upload.wikimedia.org/wikipedia/commons/thumb/3/3f/Calamari_in_Tomato_Gravy.jpg/960px-Calamari_in_Tomato_Gravy.jpg",
            "Vimal.manchanda", "CC BY-SA 4.0", "https://commons.wikimedia.org/wiki/File:Calamari_in_Tomato_Gravy.jpg"),
        ["home-mushroom-stuffed-chicken-breasts"] = new(
            "https://live.staticflickr.com/7150/13858170953_d46c51c256_b.jpg",
            "jeffreyw", "CC BY 2.0", "https://www.flickr.com/photos/jeffreyww/13858170953/"),
    };

    private static readonly Dictionary<string, DishPhoto> ByUrl = ByDish.Values.ToDictionary(p => p.Url);

    /// <summary>The credit to show with this photo; null when it is not one of ours.</summary>
    public static PhotoCreditDto? CreditFor(string? imageUrl) =>
        imageUrl is not null && ByUrl.TryGetValue(imageUrl, out var photo)
            ? new PhotoCreditDto(photo.Creator, photo.SourceUrl, photo.License, photo.LicenseUrl)
            : null;
}
