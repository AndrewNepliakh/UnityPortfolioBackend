using System.ComponentModel.DataAnnotations;

namespace UnityPortfolio.Core.Entities;

public class Company
{
    public int Id { get; set; }
    
    [Required]
    public string Name { get; set; } = string.Empty;
    
    [Required]
    public string Position { get; set; } = string.Empty;
    
    [Required]
    public string Description { get; set; } = string.Empty;
    public string LogoUrl { get; set; } = string.Empty;
    public string WebsiteUrl { get; set; } = string.Empty;
    public DateOnly StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    
    [Range(0, int.MaxValue)]
    public int SortOrder { get; set; }
}