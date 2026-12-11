using System.ComponentModel.DataAnnotations;

namespace UnityPortfolio.Core.Entities;

public class Skill
{
    public int Id { get; set; }
    
    [Required]
    public string Name { get; set; } = string.Empty;
    
    [Range(0, int.MaxValue)]
    public int CategoryId { get; set; }

    [Range(0, int.MaxValue)]
    public int SortOrder { get; set; }
}