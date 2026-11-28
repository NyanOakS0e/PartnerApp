using System;
using System.Collections.Generic;
using Erefill.Models;
using Microsoft.EntityFrameworkCore;

namespace Erefill.Context;

public partial class AppDbContext : DbContext
{
    public AppDbContext()
    {
    }

    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public virtual DbSet<PartnerMpin> PartnerMpins { get; set; }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
#warning To protect potentially sensitive information in your connection string, you should move it out of source code. You can avoid scaffolding the connection string by using the Name= syntax to read it from configuration - see https://go.microsoft.com/fwlink/?linkid=2131148. For more guidance on storing connection strings, see https://go.microsoft.com/fwlink/?LinkId=723263.
        => optionsBuilder.UseSqlServer("Server=NYANOAKSOE\\SQLEXPRESS;Database=Erefill;Trusted_Connection=True;TrustServerCertificate=True;");

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<PartnerMpin>(entity =>
        {
            entity.ToTable("PartnerMpin");

            entity.Property(e => e.Id).HasColumnName("ID");
            entity.Property(e => e.CreatedBy).HasMaxLength(50);
            entity.Property(e => e.CreatedDate).HasColumnType("datetime");
            entity.Property(e => e.DeletedDate).HasMaxLength(50);
            entity.Property(e => e.Guid)
                .HasMaxLength(50)
                .HasColumnName("GUID");
            entity.Property(e => e.Mpin)
                .HasMaxLength(200)
                .IsUnicode(false);
            entity.Property(e => e.PartnerMsisdn).HasColumnName("PartnerMSISDN");
            entity.Property(e => e.UpdatedBy).HasMaxLength(50);
            entity.Property(e => e.UpdatedDate).HasColumnType("datetime");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
