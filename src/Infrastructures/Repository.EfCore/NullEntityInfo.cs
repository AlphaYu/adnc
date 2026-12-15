namespace Adnc.Infra.Repository.EfCore;

public class NullEntityInfo : IModelConfigurationContributor
{
    public void OnModelCreating(ModelBuilder modelBuilder)
    {
    }
}
