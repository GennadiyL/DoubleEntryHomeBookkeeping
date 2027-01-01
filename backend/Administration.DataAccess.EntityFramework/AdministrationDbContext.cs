using Business.Models.Entities.Administration;
using Microsoft.EntityFrameworkCore;
using MasterEntity = Business.Models.Entities.Administration.Master;

namespace Administration.DataAccess.EntityFramework;

/// <summary>
/// Maps the administration registry directly to business entities.
/// The scoped context shares a transaction across all three repositories.
/// Owner and publication identities are assigned by the caller.
/// Separate unique indexes allow staging alongside a Created predecessor.
/// Publication timestamps retain UTC semantics after materialization.
/// Deletion evidence survives removal of the publication.
/// Connection configuration belongs to the provider module.
/// </summary>
public sealed class AdministrationDbContext : DbContext
{
	private const int KeyLength = 36;

	public AdministrationDbContext(DbContextOptions<AdministrationDbContext> options) : base(options)
	{
	}

	internal DbSet<Owner> Owners => Set<Owner>();
	internal DbSet<MasterEntity> Masters => Set<MasterEntity>();
	internal DbSet<DeletedMaster> DeletedMasters => Set<DeletedMaster>();

	protected override void OnModelCreating(ModelBuilder modelBuilder)
	{
		base.OnModelCreating(modelBuilder);
		modelBuilder.Entity<Owner>(owner =>
		{
			owner.ToTable(nameof(Owner));
			owner.Property(row => row.Id).ValueGeneratedNever();
			owner.Property(row => row.OwnerKey).IsUnicode(false).HasMaxLength(KeyLength);
			owner.HasAlternateKey(row => row.OwnerKey).HasName("UQ_Owner_OwnerKey");
		});
		modelBuilder.Entity<MasterEntity>(master =>
		{
			master.ToTable("Master", table => table.HasCheckConstraint("CK_Master_Publication",
				"([State] = 1 AND LastOriginatorContact IS NULL) OR ([State] IN (2, 3, 4, 5) AND LastOriginatorContact IS NOT NULL)"));
			master.Property(row => row.Id).ValueGeneratedNever();
			master.HasOne(row => row.Owner).WithMany().HasForeignKey(row => row.OwnerId)
				.OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_Master_Owner");
			master.Property(row => row.OriginatorKey).IsUnicode(false).HasMaxLength(KeyLength);
			master.Property(row => row.State).HasConversion<byte>();
			master.Property(row => row.LastOriginatorEdit).HasPrecision(7)
				.HasConversion(value => value, value => DateTime.SpecifyKind(value, DateTimeKind.Utc));
			master.Property(row => row.LastOriginatorContact).HasPrecision(7)
				.HasConversion(value => value, value => value.HasValue ? DateTime.SpecifyKind(value.Value, DateTimeKind.Utc) : (DateTime?)null);
			master.HasIndex(row => new { row.OwnerId, row.State, row.LastOriginatorContact })
				.HasDatabaseName("IX_Master_Owner_State_Contact");
			master.HasIndex(row => new { row.OwnerId, row.OriginatorKey }, "UX_Master_New")
				.IsUnique().HasFilter("[State] = 1");
			master.HasIndex(row => new { row.OwnerId, row.OriginatorKey }, "UX_Master_Created")
				.IsUnique().HasFilter("[State] = 2");
		});
		modelBuilder.Entity<DeletedMaster>(deleted =>
		{
			deleted.ToTable(nameof(DeletedMaster));
			deleted.Property(row => row.Id).ValueGeneratedNever();
			deleted.HasOne(row => row.Owner).WithMany().HasForeignKey(row => row.OwnerId)
				.OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_DeletedMaster_Owner");
		});
	}
}
