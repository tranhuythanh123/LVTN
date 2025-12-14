using MyWeb.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MyWeb.DataAccess.Repository.IRepository
{
	// Define the interface for the CategoryRepository
	public interface ICategoryRepository : IRepository<Category>
	{
		void Update(Category obj);
	}
}
