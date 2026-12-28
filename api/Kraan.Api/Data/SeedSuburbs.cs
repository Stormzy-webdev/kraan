namespace Kraan.Api.Data;

// The one C# list of suburbs. It must match src/data/suburbs.js (a test checks this).
// Changing it needs a new migration, because it is seeded into the database.
public static class SeedSuburbs
{
    public static readonly Suburb[] All =
    [
        New("melville", "Melville", "jhb", -26.1757, 28.0081),
        New("auckland-park", "Auckland Park", "jhb", -26.1837, 28.0035),
        New("emmarentia", "Emmarentia", "jhb", -26.1592, 28.0108),
        New("parkhurst", "Parkhurst", "jhb", -26.138, 28.018),
        New("linden", "Linden", "jhb", -26.139, 27.993),
        New("northcliff", "Northcliff", "jhb", -26.145, 27.97),
        New("greymont", "Greymont", "jhb", -26.164, 27.969),
        New("newlands-jhb", "Newlands", "jhb", -26.172, 27.96),
        New("coronationville", "Coronationville", "jhb", -26.183, 27.974),
        New("brixton", "Brixton", "jhb", -26.192, 28.0),
        New("kensington", "Kensington", "jhb", -26.193, 28.104),
        New("bez-valley", "Bezuidenhout Valley", "jhb", -26.187, 28.088),
        New("yeoville", "Yeoville", "jhb", -26.182, 28.06),
        New("berea", "Berea", "jhb", -26.183, 28.052),
        New("rosebank", "Rosebank", "jhb", -26.146, 28.043),
        New("sandton", "Sandton", "jhb", -26.107, 28.056),
        New("alexandra", "Alexandra", "jhb", -26.103, 28.096),
        New("randburg", "Randburg", "jhb", -26.094, 28.001),
        New("fourways", "Fourways", "jhb", -26.018, 28.009),
        New("midrand", "Midrand", "jhb", -25.999, 28.126),
        New("orlando-west", "Orlando West", "jhb", -26.235, 27.91),
        New("pimville", "Pimville", "jhb", -26.268, 27.9),
        New("bellville", "Bellville", "cpt", -33.9, 18.629),
        New("parow", "Parow", "cpt", -33.9, 18.59),
        New("goodwood", "Goodwood", "cpt", -33.91, 18.55),
        New("durbanville", "Durbanville", "cpt", -33.832, 18.65),
        New("kuils-river", "Kuils River", "cpt", -33.93, 18.68),
        New("mitchells-plain", "Mitchells Plain", "cpt", -34.045, 18.618),
        New("khayelitsha", "Khayelitsha", "cpt", -34.04, 18.677),
        New("gugulethu", "Gugulethu", "cpt", -33.98, 18.57),
        New("athlone", "Athlone", "cpt", -33.964, 18.505),
        New("claremont", "Claremont", "cpt", -33.984, 18.465),
        New("observatory", "Observatory", "cpt", -33.938, 18.472),
        New("woodstock", "Woodstock", "cpt", -33.928, 18.447),
        New("sea-point", "Sea Point", "cpt", -33.915, 18.387),
    ];

    private static Suburb New(string id, string name, string city, double lat, double lng) =>
        new() { Id = id, Name = name, City = city, Lat = lat, Lng = lng };
}
