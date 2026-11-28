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
        model.Entity<Topic>().HasData(
            new Topic { Id = 4, Subject = "Math", Title = "Math", Description = "Model patterns, rates of change and linear equations.", Objectives = "Connect algebraic expressions to quantities and solve for unknowns.", ExpectedKnowledge = "Signed numbers and basic arithmetic.", Opening = "If a taxi charges a starting fee, does doubling the distance double the fare?", FollowUp = "How could two journeys reveal the starting fee?" },
            new Topic { Id = 5, Subject = "Physics", Title = "Physics", Description = "Predict motion from speed, acceleration and time.", Objectives = "Distinguish speed from acceleration and track units.", ExpectedKnowledge = "Distances, times and basic arithmetic.", Opening = "Can an object move when its acceleration is zero?", FollowUp = "How would its position change each second?" },
            new Topic { Id = 6, Subject = "Chemistry", Title = "Chemistry", Description = "Count particles, compare amounts and reason about solutions.", Objectives = "Distinguish mass, amount of substance and concentration.", ExpectedKnowledge = "Ratios, multiplication and division.", Opening = "Do equal masses of two substances always contain equal numbers of molecules?", FollowUp = "How could molar mass change your prediction?" });
        model.Entity<Misconception>().HasData(
            new Misconception { Id = 4, TopicId = 4, Statement = "Doubling the input always doubles the output of a linear formula.", Correction = "A nonzero intercept is added once and does not double." },
            new Misconception { Id = 5, TopicId = 5, Statement = "Zero acceleration means zero speed.", Correction = "Zero acceleration means velocity stays constant, including a nonzero velocity." },
            new Misconception { Id = 6, TopicId = 6, Statement = "Equal masses of all substances contain equal numbers of molecules.", Correction = "Amount in moles equals mass divided by molar mass; equal masses can represent different amounts." },
            new Misconception { Id = 1, TopicId = 1, Statement = "An IP address and a MAC address do exactly the same job.", Correction = "IP addresses support routing between networks. MAC addresses identify interfaces on a local link." },
            new Misconception { Id = 2, TopicId = 2, Statement = "Every running app owns a separate physical processor core.", Correction = "A scheduler can share a core between runnable threads over time." },
            new Misconception { Id = 3, TopicId = 3, Statement = "Every for loop in C# runs exactly ten times.", Correction = "The condition and changes to loop state determine iteration count. The body can execute zero times." });
    }
}
