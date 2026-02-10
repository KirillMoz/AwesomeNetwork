using System.ComponentModel.DataAnnotations;

namespace AwesomeNetwork.ViewModels.Messages
{
    public class SendMessageViewModel
    {
        [Required]
        public string RecipientId { get; set; }

        public string RecipientName { get; set; }

        [Required(ErrorMessage = "Введите текст сообщения")]
        [StringLength(1000, ErrorMessage = "Сообщение не должно превышать 1000 символов")]
        [Display(Name = "Сообщение")]
        public string Text { get; set; }
    }
}
