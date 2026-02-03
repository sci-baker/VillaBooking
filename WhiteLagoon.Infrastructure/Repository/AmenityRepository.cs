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
    public class AmenityRepository : Repository<Amenity>, IAmenityRepository
    {
        private readonly AppDbContext _db;
        public AmenityRepository(AppDbContext db):base(db)
        {
            _db=db;
        }
   

        public void Update(Amenity entity)
        {
            _db.Amenities.Update(entity);
        }
    }
}
