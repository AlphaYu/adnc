using Microsoft.EntityFrameworkCore;

namespace Adnc.Infra.Repository;

public interface IModelConfigurationContributor
{
    void OnModelCreating(ModelBuilder modelBuilder);
}
