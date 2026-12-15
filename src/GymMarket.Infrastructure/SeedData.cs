namespace GymMarket.Infrastructure;

// The import matches wger's muscle and equipment ids through WgerId, not Id: the two are equal here only by convention.
public static class SeedData
{
    public static readonly Muscle[] Muscles =
    [
        new() { Id = 1, WgerId = 1, Name = "Bíceps" },
        new() { Id = 2, WgerId = 2, Name = "Deltoides anterior" },
        new() { Id = 3, WgerId = 3, Name = "Serrato anterior" },
        new() { Id = 4, WgerId = 4, Name = "Pectoral" },
        new() { Id = 5, WgerId = 5, Name = "Tríceps" },
        new() { Id = 6, WgerId = 6, Name = "Recto abdominal" },
        new() { Id = 7, WgerId = 7, Name = "Gemelos" },
        new() { Id = 8, WgerId = 8, Name = "Glúteos" },
        new() { Id = 9, WgerId = 9, Name = "Trapecio" },
        new() { Id = 10, WgerId = 10, Name = "Cuádriceps" },
        new() { Id = 11, WgerId = 11, Name = "Isquiotibiales" },
        new() { Id = 12, WgerId = 12, Name = "Dorsal ancho" },
        new() { Id = 13, WgerId = 13, Name = "Braquial" },
        new() { Id = 14, WgerId = 14, Name = "Oblicuos" },
        new() { Id = 15, WgerId = 15, Name = "Sóleo" },
    ];

    public static readonly Equipment[] Equipment =
    [
        new() { Id = 1, WgerId = 1, Name = "Barra" },
        new() { Id = 2, WgerId = 2, Name = "Barra Z" },
        new() { Id = 3, WgerId = 3, Name = "Mancuerna" },
        new() { Id = 4, WgerId = 4, Name = "Colchoneta" },
        new() { Id = 5, WgerId = 5, Name = "Fitball" },
        new() { Id = 6, WgerId = 6, Name = "Barra de dominadas" },
        new() { Id = 7, WgerId = 7, Name = "Peso corporal" },
        new() { Id = 8, WgerId = 8, Name = "Banco" },
        new() { Id = 9, WgerId = 9, Name = "Banco inclinado" },
        new() { Id = 10, WgerId = 10, Name = "Kettlebell" },
        new() { Id = 11, WgerId = 11, Name = "Banda elástica" },
        new() { Id = 12, WgerId = 12, Name = "Polea" },
    ];
}
