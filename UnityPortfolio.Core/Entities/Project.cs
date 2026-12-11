using System.ComponentModel.DataAnnotations;
using UnityPortfolio.Core.Enums;

namespace UnityPortfolio.Core.Entities;

public class Project
{
    public int Id { get; set; }
    
    [Required]
    public string Name { get; set; } = string.Empty;
    
    [Required]
    public string Description { get; set; } = string.Empty;
    public string ImageUrl { get; set; } = string.Empty;
    public string ProjectUrl { get; set; } = string.Empty;
    
    [EnumDataType(typeof(ProjectCategory))]
    public ProjectCategory Category { get; set; }
    
    [Range(0, int.MaxValue)]
    public int SortOrder { get; set; }
}