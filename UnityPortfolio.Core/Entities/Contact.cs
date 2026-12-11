using System.ComponentModel.DataAnnotations;
using UnityPortfolio.Core.Enums;

namespace UnityPortfolio.Core.Entities;

public class Contact
{
    public int Id { get; set; }
    
    [Required]
    public string Name { get; set; } = string.Empty;
    
    [Required]
    public string Value { get; set; } = string.Empty;
    
    public string Url { get; set; } = string.Empty;
    public string IconUrl { get; set; } = string.Empty;
    
    [EnumDataType(typeof(ContactAction))]
    public ContactAction Action { get; set; }
    
    [Range(0, int.MaxValue)]
    public int SortOrder { get; set; }
}