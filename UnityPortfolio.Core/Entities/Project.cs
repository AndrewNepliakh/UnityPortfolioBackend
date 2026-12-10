using UnityPortfolio.Core.Enums;

namespace UnityPortfolio.Core.Entities;

public class Project
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string ImageUrl { get; set; } = string.Empty;
    public string ProjectUrl { get; set; } = string.Empty;
    public ProjectCategory Category { get; set; }
    public int SortOrder { get; set; }
}