using Gesprach.Common;
using Gesprach.Data.Persistence;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace Gesprach.Controllers.Base
{
    public abstract class WebController : BaseApiController
    {
        protected readonly GesprachDbContext _dbContext;

        protected WebController(
        GesprachDbContext dbContext,
        ILogger logger
        ) : base(logger)
        {
            _dbContext = dbContext;
        }

        protected int? GetAdminId()
        {
            Claim claim = User.Claims.FirstOrDefault(o => o.Type == AuthConstants.Claim.AdminId);

            if (claim == null)
            {
                return null;
            }

            return int.Parse(claim.Value);
        }
        protected int? GetUserId()
        {
            Claim claim = User.Claims.FirstOrDefault(o => o.Type == AuthConstants.Claim.UserId);

            if (claim == null)
            {
                return null;
            }

            return int.Parse(claim.Value);
        }
        protected int? GetCustomerId()
        {
            Claim claim = User.Claims.FirstOrDefault(o => o.Type == AuthConstants.Claim.CustomerId);

            if (claim == null)
            {
                return null;
            }

            return int.Parse(claim.Value);
        }
    }
}
