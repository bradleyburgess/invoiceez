using System.ComponentModel.DataAnnotations;
using Logic.Utils.Validations;

namespace Api.DTOs.Customer;

public class CustomerEditDto
{
    public Guid? Id { get; set; }

    [Required]
    [StringLength(128)]
    public required string Name { get; set; }

    [Required]
    [StringLength(128)]
    [ValidEmailAddress]
    public required string Email { get; set; }

    [Required]
    [StringLength(32)]
    public required string Phone { get; set; }

    [Required]
    [StringLength(512)]
    public required string Address { get; set; }
}
