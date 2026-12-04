using EventManagementSystem.Models;
using Xunit;

namespace EventManagementSystem.Tests;

public class EventTests
{
    [Fact]
    public void NewEvent_ShouldHaveDefaultValues()
    {
        var eventItem = new Event();

        Assert.Equal(0, eventItem.EventId);
        Assert.Equal(string.Empty, eventItem.Title);
        Assert.Equal(string.Empty, eventItem.Description);
        Assert.Equal(string.Empty, eventItem.Venue);
        Assert.Equal(0, eventItem.Capacity);
        Assert.Equal(0, eventItem.AvailableSeats);
        Assert.False(eventItem.IsPublished);
    }

    [Fact]
    public void Event_ShouldStoreAssignedValues()
    {
        var eventItem = new Event
        {
            Title = "Annual Tech Fest 2026",
            Description = "Technical festival",
            Venue = "College Auditorium, Bhopal",
            Capacity = 100,
            AvailableSeats = 100
        };

        Assert.Equal("Annual Tech Fest 2026", eventItem.Title);
        Assert.Equal("Technical festival", eventItem.Description);
        Assert.Equal("College Auditorium, Bhopal", eventItem.Venue);
        Assert.Equal(100, eventItem.Capacity);
        Assert.Equal(100, eventItem.AvailableSeats);
    }

    [Fact]
    public void NewEvent_ShouldRemainUnpublished()
    {
        var eventItem = new Event();

        Assert.False(eventItem.IsPublished);
    }
}
