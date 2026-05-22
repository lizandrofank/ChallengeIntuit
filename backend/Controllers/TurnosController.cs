using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TurnosMedicos.Data;
using TurnosMedicos.Helpers;
using TurnosMedicos.Models;

namespace TurnosMedicos.Controllers;

[ApiController]
[Route("[controller]")]
public class TurnosController : ControllerBase
{
    private readonly AppDbContext _context;

    public TurnosController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var turnos = await TurnosActivos().ToListAsync();
        return Ok(turnos);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(int id)
    {
        var turno = await TurnosActivos().FirstOrDefaultAsync(t => t.Id == id);

        if (turno == null)
            return NotFound();

        return Ok(turno);
    }

    [HttpPost]
    public async Task<IActionResult> CrearTurno([FromBody] Turno turno)
    {
        var paciente = await _context.Pacientes
            .FirstOrDefaultAsync(p => 
            p.Id == turno.PacienteId 
            && p.isActive);
        if (paciente == null)
        {
            return NotFound(new
            {
                mensaje = "Paciente no encontrado."
            });
        }

        // Limpieza automática de bloqueo vencido
        if (
            paciente.Bloqueado &&
            paciente.FechaBloqueo.HasValue &&
            paciente.FechaBloqueo <= DateTime.Now
        )
        {
            paciente.Bloqueado = false;
            paciente.NoShowCount = 0;
            paciente.FechaBloqueo = null;

            await _context.SaveChangesAsync();
        }

        // Validar bloqueo activo
        if (
            paciente.Bloqueado &&
            paciente.FechaBloqueo.HasValue &&
            paciente.FechaBloqueo > DateTime.Now
        )
        {
            return BadRequest(new
            {
                mensaje =
                    $"El paciente se encuentra bloqueado hasta {paciente.FechaBloqueo.Value:dd/MM/yyyy}."
            });
        }

        var medicoExiste = await _context.Medicos
            .AnyAsync(m => m.Id == turno.MedicoId);

        if (!medicoExiste)
        {
            return NotFound(new
            {
                mensaje = "Médico no encontrado."
            });
        }

        // Validar conflicto de horarios
        var turnoConflicto = await _context.Turnos.AnyAsync(t =>
            t.MedicoId == turno.MedicoId &&
            t.FechaHora == turno.FechaHora &&
            t.Estado != EstadoTurno.Cancelado &&
            t.Paciente != null &&
            t.Paciente.isActive
        );

        if (turnoConflicto)
        {
            return BadRequest(new
            {
                mensaje = "El médico ya tiene un turno en ese horario."
            });
        }

        turno.FechaCreacion = DateTime.Now;
        turno.Estado = EstadoTurno.Pendiente;
        _context.Turnos.Add(turno);
        await _context.SaveChangesAsync();
        return CreatedAtAction(nameof(GetById), new { id = turno.Id }, turno);
    }

    [HttpPut("{id}/cancelar")]
    public async Task<IActionResult> CancelarTurno(int id)
    {
        var turno = await TurnosActivos().FirstOrDefaultAsync(t => t.Id == id);

        if (turno == null)
            return NotFound();

        if (turno.Paciente == null)
        {
            return BadRequest(new
            {
                mensaje = "El turno no tiene un paciente asociado."
            });
        }

        // No permitir cancelar turnos pasados
        if (turno.FechaHora < DateTime.Now)
        {
            return BadRequest(new
            {
                mensaje = "No se puede cancelar un turno pasado."
            });
        }

        //  Estados que pueden cancelarse
        if (
            turno.Estado != EstadoTurno.Pendiente &&
            turno.Estado != EstadoTurno.Confirmado
        )
        {
            return BadRequest(new
            {
                mensaje =
                    "Solo pueden cancelarse turnos pendientes o confirmados."
            });
        }

        var horasRestantes = turno.FechaHora - DateTime.Now;

        turno.Estado = EstadoTurno.Cancelado;

        // Penalización si cancela con menos de 24 hs
        if (horasRestantes > TimeSpan.Zero &&
        horasRestantes < TimeSpan.FromHours(24))
        {
            turno.Paciente.NoShowCount++;

            if (turno.Paciente.NoShowCount >= 3)
            {
                turno.Paciente.Bloqueado = true;
                turno.Paciente.FechaBloqueo =
                    DateTime.Now.AddDays(30);
            }
        }

        await _context.SaveChangesAsync();

        return Ok(turno);
    }

    [HttpPost("{id}/ausencia")]
    public async Task<IActionResult> MarcarAusencia(int id)
    {
        var turno = await TurnosActivos().FirstOrDefaultAsync(t => t.Id == id);

        if (turno == null)
            return NotFound();

        if (turno.Paciente == null)
        {
            return BadRequest(new
            {
                mensaje = "El turno no tiene un paciente asociado."
            });
        }

        // Evitar marcar ausencia varias veces
        if (turno.Estado == EstadoTurno.NoShow)
        {
            return BadRequest(new
            {
                mensaje = "El turno ya fue marcado como ausencia."
            });
        }

        // No permitir ausencia en cancelados
        if (turno.Estado == EstadoTurno.Cancelado)
        {
            return BadRequest(new
            {
                mensaje =
                    "No puede marcarse ausencia sobre un turno cancelado."
            });
        }

        // Estados validos para marcar ausencia
        if (
            turno.Estado != EstadoTurno.Pendiente &&
            turno.Estado != EstadoTurno.Confirmado
        )
        {
            return BadRequest(new
            {
                mensaje =
                    "Solo puede registrarse ausencia en turnos pendientes o confirmados."
            });
        }

        
        if (!turno.FechaHora.IsWithinCancellationWindow())
        {
            return BadRequest(new
            {
                mensaje =
                    "La ausencia solo puede registrarse dentro de las 24 horas del turno."
            });
        }

        turno.Estado = EstadoTurno.NoShow;

        turno.Paciente.NoShowCount++;

        // Bloqueo automático
        if (turno.Paciente.NoShowCount >= 3)
        {
            turno.Paciente.Bloqueado = true;
            turno.Paciente.FechaBloqueo =
                DateTime.Now.AddDays(30);
        }

        await _context.SaveChangesAsync();

        return Ok(turno);
    }

    [HttpPut("{id}/estado")]
    public async Task<IActionResult> ActualizarEstado(
        int id,
        [FromBody] ActualizarEstadoRequest request
    )
    {
        var turno = await TurnosActivos().FirstOrDefaultAsync(t => t.Id == id);

        if (turno == null)
            return NotFound();

        // Validaciones sobre estados
        if (
            turno.Estado == EstadoTurno.NoShow &&
            request.Estado != EstadoTurno.NoShow
        )
        {
            return BadRequest(new
            {
                mensaje =
                    "No puede modificarse un turno marcado como NoShow."
            });
        }

        if (
            turno.Estado == EstadoTurno.Cancelado &&
            request.Estado != EstadoTurno.Cancelado
        )
        {
            return BadRequest(new
            {
                mensaje =
                    "No puede modificarse un turno cancelado."
            });
        }
        if (
            turno.Estado == EstadoTurno.Atendido &&
            request.Estado != EstadoTurno.Atendido
        )
        {
            return BadRequest(new
            {
              mensaje ="No puede modificarse un turno atendido."
            });
        }
        turno.Estado = request.Estado;

        await _context.SaveChangesAsync();

        return Ok(turno);
    }

    private IQueryable<Turno> TurnosActivos()
    {
        return _context.Turnos
            .Include(t => t.Paciente)
            .Include(t => t.Medico)
            .Where(t => t.Paciente != null &&  t.Paciente.isActive);
    }
}

public class ActualizarEstadoRequest
{
    public EstadoTurno Estado { get; set; }
}
