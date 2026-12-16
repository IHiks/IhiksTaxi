using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace IhiksTaxi.DAL;

public class IhiksTaxiDbContextFactory : IDesignTimeDbContextFactory<IhiksTaxiDbContext>
{
	public IhiksTaxiDbContext CreateDbContext(string[] args)
	{
		var options = new DbContextOptionsBuilder<IhiksTaxiDbContext>()
			.UseNpgsql(LocalSettings.GetConnectionString())
			.Options;

		return new IhiksTaxiDbContext(options);
	}
}
