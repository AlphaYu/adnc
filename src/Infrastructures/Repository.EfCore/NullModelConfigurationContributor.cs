namespace Adnc.Infra.Repository.EfCore;

public class NullModelConfigurationContributor : IModelConfigurationContributor
{
    public void OnModelCreating(ModelBuilder modelBuilder)
    {
    }
}
