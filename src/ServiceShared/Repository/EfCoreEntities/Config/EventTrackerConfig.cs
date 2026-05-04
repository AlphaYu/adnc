namespace Adnc.Shared.Repository.EfCoreEntities.Config;

public abstract class BaseEventTrackerConfig<TTracker> : IEntityTypeConfiguration<TTracker> where TTracker : BaseEventTracker
{
    public void Configure(EntityTypeBuilder<TTracker> builder)
    {
        builder.Property(x => x.TrackerName).HasMaxLength(BaseEventTracker.TrackerName_MaxLength);
        builder.HasIndex(x => new { x.EventId, x.TrackerName }, "uk_eventid_trackername").IsUnique();
    }
}
