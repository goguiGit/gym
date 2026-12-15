namespace GymMarket.Domain.Entities;

public class Muscle
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public int? WgerId { get; set; }
}
