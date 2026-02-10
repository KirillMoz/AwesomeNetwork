using System.Linq;
using System.Threading.Tasks;
using AwesomeNetwork.Data;
using AwesomeNetwork.Models.Users;
using AwesomeNetwork.ViewModels.Account;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AwesomeNetwork.Controllers
{
    [Authorize]
    public class FriendsController : Controller
    {
        private readonly UserManager<User> _userManager;
        private readonly ApplicationDbContext _context;

        public FriendsController(UserManager<User> userManager, ApplicationDbContext context)
        {
            _userManager = userManager;
            _context = context;
        }

        [HttpGet]
        [Route("Friends")]
        public async Task<IActionResult> Index()
        {
            var currentUser = await _userManager.GetUserAsync(User);
            var friendIds = await _context.Friends
                .Where(f => f.UserId == currentUser.Id)
                .Select(f => f.FriendId)
                .ToListAsync();

            var friends = await _userManager.Users
                .Where(u => friendIds.Contains(u.Id))
                .Select(u => new UserSearchViewModel
                {
                    Id = u.Id,
                    FirstName = u.FirstName,
                    LastName = u.LastName,
                    UserName = u.UserName,
                    IsFriend = true
                })
                .ToListAsync();

            return View(friends);
        }

        [HttpGet]
        [Route("Friends/Search")]
        public async Task<IActionResult> Search(string query)
        {
            if (string.IsNullOrWhiteSpace(query))
                return View(Enumerable.Empty<UserSearchViewModel>());

            var currentUser = await _userManager.GetUserAsync(User);
            var friendIds = await _context.Friends
                .Where(f => f.UserId == currentUser.Id)
                .Select(f => f.FriendId)
                .ToListAsync();

            var users = await _userManager.Users
                .Where(u => u.Id != currentUser.Id &&
                    (u.FirstName.Contains(query) || u.LastName.Contains(query)))
                .Select(u => new UserSearchViewModel
                {
                    Id = u.Id,
                    FirstName = u.FirstName,
                    LastName = u.LastName,
                    UserName = u.UserName,
                    IsFriend = friendIds.Contains(u.Id)
                })
                .Take(20)
                .ToListAsync();

            return View(users);
        }

        [HttpPost]
        [Route("Friends/Add/{id}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Add(string id)
        {
            var currentUser = await _userManager.GetUserAsync(User);
            var friendUser = await _userManager.FindByIdAsync(id);

            if (friendUser == null || friendUser.Id == currentUser.Id)
                return NotFound();

            var existingFriend = await _context.Friends
                .FirstOrDefaultAsync(f => f.UserId == currentUser.Id && f.FriendId == id);

            if (existingFriend == null)
            {
                _context.Friends.Add(new Friend
                {
                    UserId = currentUser.Id,
                    FriendId = id
                });
                await _context.SaveChangesAsync();
            }

            return RedirectToAction("Index");
        }

        [HttpPost]
        [Route("Friends/Remove/{id}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Remove(string id)
        {
            var currentUser = await _userManager.GetUserAsync(User);
            var friend = await _context.Friends
                .FirstOrDefaultAsync(f => f.UserId == currentUser.Id && f.FriendId == id);

            if (friend != null)
            {
                _context.Friends.Remove(friend);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction("Index");
        }
    }
}
