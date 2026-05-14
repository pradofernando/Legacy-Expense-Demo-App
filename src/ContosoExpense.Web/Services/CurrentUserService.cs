using System.Linq;
using ContosoExpense.Web.Data;
using ContosoExpense.Web.Models;
using Microsoft.AspNetCore.Http;

namespace ContosoExpense.Web.Services
{
    public interface ICurrentUserService
    {
        User? Current { get; }
        int CurrentUserId { get; }
        void SetCurrentUser(int userId);
    }

    public class CurrentUserService : ICurrentUserService
    {
        private const string SessionKey = "CurrentUserId";
        private readonly IHttpContextAccessor _http;
        private readonly ContosoDbContext _db;
        private User? _cached;

        public CurrentUserService(IHttpContextAccessor http, ContosoDbContext db)
        {
            _http = http;
            _db = db;
        }

        public int CurrentUserId
        {
            get
            {
                var session = _http.HttpContext?.Session;
                if (session == null) return 0;
                var id = session.GetInt32(SessionKey);
                if (id.HasValue) return id.Value;

                var firstEmployeeId = _db.Users
                    .Where(u => u.Role == UserRole.Employee)
                    .OrderBy(u => u.Id)
                    .Select(u => u.Id)
                    .FirstOrDefault();

                if (firstEmployeeId != 0)
                {
                    session.SetInt32(SessionKey, firstEmployeeId);
                }
                return firstEmployeeId;
            }
        }

        public User? Current
        {
            get
            {
                if (_cached != null) return _cached;
                var id = CurrentUserId;
                if (id == 0) return null;
                _cached = _db.Users.FirstOrDefault(u => u.Id == id);
                return _cached;
            }
        }

        public void SetCurrentUser(int userId)
        {
            _http.HttpContext?.Session.SetInt32(SessionKey, userId);
            _cached = null;
        }
    }
}
