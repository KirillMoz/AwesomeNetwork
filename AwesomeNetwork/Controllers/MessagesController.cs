using System;
using System.Linq;
using System.Threading.Tasks;
using AwesomeNetwork.Data;
using AwesomeNetwork.Models.Users;
using AwesomeNetwork.ViewModels.Messages;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AwesomeNetwork.Controllers
{
    [Authorize]
    public class MessagesController : Controller
    {
        private readonly UserManager<User> _userManager;
        private readonly ApplicationDbContext _context;

        public MessagesController(UserManager<User> userManager, ApplicationDbContext context)
        {
            _userManager = userManager;
            _context = context;
        }

        [HttpGet]
        [Route("Messages")]
        public async Task<IActionResult> Index()
        {
            var currentUser = await _userManager.GetUserAsync(User);

            var messages = await _context.Messages
                .Where(m => m.RecipientId == currentUser.Id)
                .OrderByDescending(m => m.SentAt)
                .Select(m => new MessageViewModel
                {
                    Id = m.Id,
                    Text = m.Text,
                    SentAt = m.SentAt,
                    SenderId = m.SenderId,
                    SenderName = m.Sender.FirstName + " " + m.Sender.LastName
                })
                .ToListAsync();

            return View(messages);
        }

        [HttpGet]
        [Route("Messages/From/{userId}")]
        public async Task<IActionResult> FromUser(string userId)
        {
            var currentUser = await _userManager.GetUserAsync(User);
            var sender = await _userManager.FindByIdAsync(userId);

            if (sender == null)
                return NotFound();

            var messages = await _context.Messages
                .Where(m => m.RecipientId == currentUser.Id && m.SenderId == userId)
                .OrderByDescending(m => m.SentAt)
                .Select(m => new MessageViewModel
                {
                    Id = m.Id,
                    Text = m.Text,
                    SentAt = m.SentAt,
                    SenderId = m.SenderId,
                    SenderName = m.Sender.FirstName + " " + m.Sender.LastName
                })
                .ToListAsync();

            ViewBag.SenderName = $"{sender.FirstName} {sender.LastName}";
            ViewBag.SenderId = userId;

            return View(messages);
        }

        [HttpGet]
        [Route("Messages/Send/{recipientId}")]
        public async Task<IActionResult> Send(string recipientId)
        {
            var currentUser = await _userManager.GetUserAsync(User);
            var recipient = await _userManager.FindByIdAsync(recipientId);

            if (recipient == null)
                return NotFound();

            var isFriend = await _context.Friends
                .AnyAsync(f => f.UserId == currentUser.Id && f.FriendId == recipientId);

            if (!isFriend)
            {
                TempData["Error"] = "Отправлять сообщения можно только друзьям";
                return RedirectToAction("Index", "Friends");
            }

            var model = new SendMessageViewModel
            {
                RecipientId = recipientId,
                RecipientName = $"{recipient.FirstName} {recipient.LastName}"
            };

            return View(model);
        }

        [HttpPost]
        [Route("Messages/SendMessage")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SendMessage(SendMessageViewModel model)
        {
            var currentUser = await _userManager.GetUserAsync(User);
            var recipient = await _userManager.FindByIdAsync(model.RecipientId);

            if (recipient == null)
                return NotFound();

            var isFriend = await _context.Friends
                .AnyAsync(f => f.UserId == currentUser.Id && f.FriendId == model.RecipientId);

            if (!isFriend)
            {
                ModelState.AddModelError("", "Отправлять сообщения можно только друзьям");
                model.RecipientName = $"{recipient.FirstName} {recipient.LastName}";
                return View(model);
            }

            if (!ModelState.IsValid)
            {
                model.RecipientName = $"{recipient.FirstName} {recipient.LastName}";
                return View(model);
            }

            var message = new Message
            {
                SenderId = currentUser.Id,
                RecipientId = model.RecipientId,
                Text = model.Text,
                SentAt = DateTime.UtcNow
            };

            _context.Messages.Add(message);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Сообщение отправлено";
            return RedirectToAction("Index", "Friends");
        }
    }
}
