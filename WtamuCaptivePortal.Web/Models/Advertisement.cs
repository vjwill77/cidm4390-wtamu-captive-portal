using System.ComponentModel.DataAnnotations;

namespace WtamuCaptivePortal.Web.Models;

public class Advertisement
{
    public int Id { get; set; }

    [Required, MaxLength(150)]
    public string Title { get; set; } = string.Empty;

    [Required, MaxLength(500)]
    public string ImagePath { get; set; } = string.Empty;

    [Required, Url, MaxLength(500)]
    public string TargetUrl { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public int ClickCount { get; set; } = 0;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}