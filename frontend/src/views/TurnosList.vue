<template>
  <div>
    <h2>Turnos</h2>
    <table v-if="turnos.length">
      <thead>
        <tr>
          <th>#</th>
          <th>Paciente</th>
          <th>Médico</th>
          <th>Especialidad</th>
          <th>Fecha y hora</th>
          <th>Estado</th>
          <th>Motivo</th>
          <th>Acciones</th>
        </tr>
      </thead>
      <tbody>
        <tr v-for="turno in turnos" :key="turno.id">
          <td>{{ turno.id }}</td>
          <td>{{ turno.paciente?.nombreCompleto }}</td>
          <td>{{ turno.medico?.nombreCompleto }}</td>
          <td>{{ turno.medico?.especialidad }}</td>
          <td>{{ formatFecha(turno.fechaHora) }}</td>
          <td>
            <span :class="['badge', `badge-${turno.estado?.toLowerCase()}`]">{{ turno.estado }}</span>
          </td>
          <td>{{ turno.motivo }}</td>
          <td>
            <div class="actions-container">
              <router-link :to="`/turnos/${turno.id}`" class="btn-view">Ver</router-link>
              <button class="btn-danger" @click="cancelar(turno.id)">Cancelar</button>
            </div>
          </td>
        </tr>
      </tbody>
    </table>
    <p v-else>No hay turnos registrados.</p>
  </div>
</template>

<script>
import Swal from 'sweetalert2'
import { turnosApi } from '../services/api'

export default {
  name: 'TurnosList',
  data() {
    return {
      turnos: []
    }
  },
  async mounted() {
    try {
      const res = await turnosApi.getAll()
      this.turnos = res.data
    } catch (error) {
      Swal.fire({ 
        icon: 'error',
        title: 'Error',
        text: 'No se pudieron cargar los turnos.',
        toast: true,
        position: 'top-end',
        showConfirmButton: false
      });
    }
  },
  methods: {
    formatFecha(fecha) {
      return new Date(fecha).toLocaleString('es-AR')
    },
    async cancelar(id) {
      const result = await Swal.fire({
        title: '¿Estás seguro?',
        text: "Esta acción cancelará el turno definitivamente.",
        icon: 'warning',
        showCancelButton: true,
        confirmButtonColor: '#d32f2f',
        cancelButtonColor: '#6e7881',
        confirmButtonText: 'Sí, cancelar turno',
        cancelButtonText: 'No, volver'
      });

      if (result.isConfirmed) {
        try {
          const res = await turnosApi.cancelar(id);
          this.turnos = this.turnos.map(t => t.id === id ? { ...t, ...res.data } : t);
          Swal.fire({ 
            icon: 'success',
            title: 'Cancelado',
            text: 'El turno ha sido cancelado.',
            toast: true,
            position: 'top-end',
            showConfirmButton: false,
            timer: 4000
          });
        } catch (error) {
          const mensaje = error.response?.data?.mensaje || 'No se pudo cancelar el turno.';
          Swal.fire({ 
            icon: 'error',
            title: 'Error',
            text: mensaje,
            toast: true, position: 'top-end', showConfirmButton: false, timer: 5000
          });
        }
      }
    }
  }
}
</script>

<style scoped>
.actions-container {
  display: flex;
  gap: 8px;
  align-items: center;
}

.btn-view {
  display: inline-block;
  padding: 6px 14px;
  background-color: #1a73e8;
  color: white;
  text-decoration: none;
  border-radius: 4px;
  font-size: 13px;
  font-weight: 500;
  text-align: center;
  transition: background-color 0.2s ease, box-shadow 0.2s;
}

.btn-view:hover {
  background-color: #1557b0;
  color: white;
  box-shadow: 0 1px 3px rgba(0,0,0,0.2);
}

.badge {
  padding: 3px 10px;
  border-radius: 12px;
  font-size: 12px;
  font-weight: 600;
}
.badge-pendiente   { background: #fff3cd; color: #856404; }
.badge-confirmado  { background: #d4edda; color: #155724; }
.badge-cancelado   { background: #f8d7da; color: #721c24; }
.badge-atendido    { background: #d1ecf1; color: #0c5460; }
.badge-noshow      { background: #e2e3e5; color: #383d41; }
</style>
