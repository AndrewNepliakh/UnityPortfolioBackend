using UnityPortfolio.Core.Enums;

namespace UnityPortfolio.Core.Entities;

public class Contact
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public string IconUrl { get; set; } = string.Empty;
    public ContactAction Action { get; set; }
    public int SortOrder { get; set; }
}