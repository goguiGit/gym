namespace GymMarket.Domain.Entities;

public class Equipment
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public int? WgerId { get; set; }
}
