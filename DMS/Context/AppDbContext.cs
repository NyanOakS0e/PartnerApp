using System;
using System.Collections.Generic;
using DMS.Models;
using Microsoft.EntityFrameworkCore;

namespace DMS.Context;

public partial class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public virtual DbSet<Partner> Partners { get; set; }

    public virtual DbSet<PartnerHierarchy> PartnerHierarchies { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Partner>(entity =>
        {
            entity.ToTable("Partner");

            entity.Property(e => e.Id).HasColumnName("ID");
            entity.Property(e => e.CreatedBy).HasMaxLength(50);
            entity.Property(e => e.CreatedDate).HasColumnType("datetime");
            entity.Property(e => e.DeletedBy).HasMaxLength(50);
            entity.Property(e => e.DeletedDate).HasColumnType("datetime");
            entity.Property(e => e.Guid)
                .HasMaxLength(50)
                .HasColumnName("GUID");
            entity.Property(e => e.PartnerCode).HasMaxLength(50);
            entity.Property(e => e.PartnerMsisdn).HasColumnName("PartnerMSISDN");
            entity.Property(e => e.PartnerType).HasMaxLength(50);
            entity.Property(e => e.UpdatedBy).HasMaxLength(50);
            entity.Property(e => e.UpdatedDate).HasColumnType("datetime");
        });

        modelBuilder.Entity<PartnerHierarchy>(entity =>
        {
            entity.ToTable("PartnerHierarchy");

            entity.Property(e => e.Id).HasColumnName("ID");
            entity.Property(e => e.ChildPartnerCode).HasMaxLength(50);
            entity.Property(e => e.ChildPartnerGuid)
                .HasMaxLength(50)
                .HasColumnName("ChildPartnerGUID");
            entity.Property(e => e.CreatedBy).HasMaxLength(50);
            entity.Property(e => e.CreatedDate).HasColumnType("datetime");
            entity.Property(e => e.DeletedBy).HasMaxLength(50);
            entity.Property(e => e.DeletedDate).HasColumnType("datetime");
            entity.Property(e => e.Guid)
                .HasMaxLength(50)
                .HasColumnName("GUID");
            entity.Property(e => e.ParentPartnerCode).HasMaxLength(50);
            entity.Property(e => e.ParentPartnerGuid)
                .HasMaxLength(50)
                .HasColumnName("ParentPartnerGUID");
            entity.Property(e => e.UpdatedBy).HasMaxLength(50);
            entity.Property(e => e.UpdatedDate).HasColumnType("datetime");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
