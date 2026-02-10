namespace AwesomeNetwork.Models.Users
{
    public class Friend
    {
        public string UserId { get; set; }
        public User User { get; set; }

        public string FriendId { get; set; }
        public User FriendUser { get; set; }
    }
}
