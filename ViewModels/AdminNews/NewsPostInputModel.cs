using System.ComponentModel.DataAnnotations;
using ascending_dispersion_game.Models;

namespace ascending_dispersion_game.ViewModels.AdminNews;

/// <summary>Форма новости: только текст. Автор и дата назначаются сервером.</summary>
public class NewsPostInputModel
{
    [Required(ErrorMessage = "Укажите заголовок.")]
    [StringLength(NewsPost.TitleMaxLength, ErrorMessage = "Заголовок — не длиннее {1} символов.")]
    [Display(Name = "Заголовок")]
    public string Title { get; set; } = "";

    [Required(ErrorMessage = "Укажите текст.")]
    [StringLength(NewsPost.BodyMaxLength, ErrorMessage = "Текст — не длиннее {1} символов.")]
    [Display(Name = "Текст")]
    public string Body { get; set; } = "";
}
