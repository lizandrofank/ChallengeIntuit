<template>
  <div class="card" style="max-width: 560px">
    <h2>Nuevo turno</h2>
    <form @submit.prevent="guardar">
      <div class="form-group">
        <label>Paciente</label>
        <select v-model="form.pacienteId">
          <option value="">Seleccioná un paciente</option>
          <option v-for="p in pacientes" :key="p.id" :value="p.id">
            {{ p.nombreCompleto }} — DNI {{ p.dni }}
          </option>
        </select>
      </div>
      <div class="form-group">
        <label>Médico</label>
        <select v-model="form.medicoId">
          <option value="">Seleccioná un médico</option>
          <option v-for="m in medicos" :key="m.id" :value="m.id">
            {{ m.nombreCompleto }} — {{ m.especialidad }}
          </option>
        </select>
      </div>
      <div class="form-group">
        <label>Fecha y hora</label>
        <input type="datetime-local" v-model="form.fechaHora" />
      </div>
      <div class="form-group">
        <label>Motivo</label>
        <input type="text" v-model="form.motivo" placeholder="Motivo de la consulta" />
      </div>
      <button type="submit">Confirmar turno</button>
    </form>
  </div>
</template>

<script>
import Swal from 'sweetalert2'
import { turnosApi, pacientesApi, medicosApi } from '../services/api'

export default {
  name: 'TurnoNuevo',
  data() {
    return {
      form: {
        pacienteId: '',
        medicoId: '',
        fechaHora: '',
        motivo: ''
      },
      pacientes: [],
      medicos: []
    }
  },
  async mounted() {
    try {
      const [pRes, mRes] = await Promise.all([pacientesApi.getAll(), medicosApi.getAll()])
      this.pacientes = pRes.data
      this.medicos = mRes.data
    } catch (error) {
      Swal.fire({ 
        icon: 'error',
        title: 'Error de carga',
        toast: true,
        position: 'top-end',
        showConfirmButton: false,
        text: 'No se pudo obtener la información de pacientes y médicos.',
        confirmButtonColor: '#1a73e8'
      });
    }
  },
  methods: {
    async guardar() {
      try {
        const response = await turnosApi.create({
          pacienteId: Number(this.form.pacienteId),
          medicoId: Number(this.form.medicoId),
          fechaHora: this.form.fechaHora,
          motivo: this.form.motivo
        })

        await Swal.fire({
          icon: 'success',
          title: '¡Turno Creado!',
          text: 'El turno se ha registrado con éxito.',
          toast: true, 
          position: 'top-end', 
          timer: 4000,
          showConfirmButton: false
        })

        this.$router.push('/turnos')
      } catch (error) {
        console.error('Error al guardar el turno:', error); 
        const mensaje = error.response?.data?.mensaje || 'Error al procesar la solicitud.';
        Swal.fire({ 
          icon: 'error',
          title: 'No se pudo crear el turno',
          text: mensaje,
          toast: true, 
          position: 'top-end', 
          showConfirmButton: false, 
          timer: 5000 
        });
      }
    }
  }
}
</script>
