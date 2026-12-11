namespace GymMarket.Api.Data;

public class Muscle
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public int? WgerId { get; set; }
}

public class Equipment
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public int? WgerId { get; set; }
}
