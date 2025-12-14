using MyWeb.DataAccess.Data;
using MyWeb.DataAccess.Repository.IRepository;
using MyWeb.Models;
using MyWeb.Models.DTO;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Text;
using System.Threading.Tasks;

namespace MyWeb.DataAccess.Repository
{
	public class ProductResponseRepository : Repository<ProductResponse>, IProductResponseRepository
    {
		private ApplicationDbContext _db;
		public ProductResponseRepository(ApplicationDbContext db) : base(db)
		{
			_db = db;
		}

		
	}
}
