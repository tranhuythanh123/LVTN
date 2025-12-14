using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Text;
using System.Threading.Tasks;

namespace MyWeb.DataAccess.Repository.IRepository
{
	// Define the IRepository interface
	// la interface cua Repository
	public interface IRepository<T> where T : class
	{
		//T - Category
		IEnumerable<T> GetAll(Expression<Func<T, bool>>? filter=null, string? includeProperties = null); //Retrieve multiple records (as a list) from the database.
		T Get(Expression<Func<T, bool>> filter, string? includeProperties = null, bool tracked = false); //A boolean flag to specify if the entity should be tracked by Entity Framework.
        void Add(T entity);
		void Remove(T entity);
		void RemoveRange(IEnumerable<T> entity);
	}
}
