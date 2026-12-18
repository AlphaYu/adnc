namespace Adnc.Infra.Repository.EfCore;

public interface IModelConfigurationContributor
{
    void OnModelCreating(ModelBuilder modelBuilder);
}
