using Microsoft.EntityFrameworkCore;
namespace TeachBackAI.Web.Data;

public class ClassroomDb(DbContextOptions<ClassroomDb> options) : DbContext(options)
{
    public DbSet<Student> Students => Set<Student>();
    public DbSet<Topic> Topics => Set<Topic>();
    public DbSet<TeachingSession> Sessions => Set<TeachingSession>();
    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<TeachingSession>().HasOne<Student>().WithMany().HasForeignKey(s => s.StudentId);
        model.Entity<TeachingSession>().HasOne<Misconception>().WithMany().HasForeignKey(s => s.MisconceptionId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<TeachingSession>().HasOne<Misconception>().WithMany().HasForeignKey(s => s.HiddenMisconceptionId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<TeachingSession>().Property(s => s.Persona).HasDefaultValue(TeachingOptions.DefaultPersona);
        model.Entity<TeachingSession>().Property(s => s.Language).HasDefaultValue(TeachingOptions.DefaultLanguage);
        model.Entity<Topic>().HasData(
            new Topic { Id = 1, Subject = "Networking", Title = "IP addresses and MAC addresses", Description = "Follow a packet from a laptop to another network.", Objectives = "Distinguish network and link-layer addressing. Explain what changes at a router.", ExpectedKnowledge = "Devices can exchange data over a network.", Opening = "My laptop has an IP address and a MAC address. Why does it need both?", FollowUp = "What happens to the addresses when a router forwards my packet?" },
            new Topic { Id = 2, Subject = "Systems", Title = "Operating system functions", Description = "Explore how programs share memory, devices and processor time.", Objectives = "Describe scheduling, memory isolation and device management.", ExpectedKnowledge = "Applications run on computer hardware.", Opening = "How can my music keep playing while I type in another app?", FollowUp = "If two apps need the same processor core, how can both make progress?" },
            new Topic { Id = 3, Subject = "Programming", Title = "Programming loops in C#", Description = "Trace a loop and explain exactly when it stops.", Objectives = "Trace initialization, condition and update. Compare while and do-while.", ExpectedKnowledge = "Variables, comparisons and simple C# expressions.", Opening = "How does a C# loop decide whether to run its body again?", FollowUp = "Could you trace a loop whose condition is false on the first check?" });
        model.Entity<Misconception>().HasData(
            new Misconception { Id = 1, TopicId = 1, Statement = "An IP address and a MAC address do exactly the same job.", Correction = "IP addresses support routing between networks. MAC addresses identify interfaces on a local link." },
            new Misconception { Id = 2, TopicId = 2, Statement = "Every running app owns a separate physical processor core.", Correction = "A scheduler can share a core between runnable threads over time." },
            new Misconception { Id = 3, TopicId = 3, Statement = "Every for loop in C# runs exactly ten times.", Correction = "The condition and changes to loop state determine iteration count. The body can execute zero times." });
    }
}
