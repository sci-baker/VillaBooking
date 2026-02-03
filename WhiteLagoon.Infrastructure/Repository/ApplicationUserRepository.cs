using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Text;
using System.Threading.Tasks;
using WhiteLagoon.Domain.Entities;
using WhiteLagoon.Infrastructure.Data;
using WhiteLagoonApplication.Common.Interfaces;

namespace WhiteLagoon.Infrastructure.Repository
{
    public class ApplicationUserRepository : Repository<ApplicationUser>, IApplicationUserRepository
    {
        private readonly AppDbContext _db;
        public ApplicationUserRepository(AppDbContext db):base(db)
        {
            _db=db;
        }
   

        public void Update(ApplicationUser entity)
        {
            _db.ApplicationUsers.Update(entity);
        }
    }
}
