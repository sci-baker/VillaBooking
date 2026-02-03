using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using WhiteLagoon.Infrastructure.Data;
using WhiteLagoonApplication.Common.Interfaces;

namespace WhiteLagoon.Infrastructure.Repository
{
    public class UnitOfWork : IUnitOfWork
    {
        private readonly AppDbContext _db;
        public IVillaRepository Villa { get; private set; }

        public IVillaNumberRepository VillaNumber { get; private set; }

        public IAmenityRepository Amenity { get; private set; }

        public IBookingRepository Booking { get; private set; }

        public IApplicationUserRepository User { get; private set; }

        public UnitOfWork(AppDbContext db)
        {
            _db = db;
            Villa = new VillaRepository(db);
            VillaNumber = new VillaNumberRepository(db);
            Amenity = new AmenityRepository(db);
            Booking = new BookingRepository(db);
            User = new ApplicationUserRepository(db);
        }

        public void Save()
        {
            _db.SaveChanges();
        }
    }
}
