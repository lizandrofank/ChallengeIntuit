<template>
  <div>
    <div style="display: flex; justify-content: space-between; align-items: center; margin-bottom: 20px;">
      <h2>Pacientes</h2>
      <button class="btn-primary" @click="abrirFormulario()">Nuevo Paciente</button>
    </div>
    <table v-if="pacientes.length">
      <thead>
        <tr>
          <th>#</th>
          <th>Nombre</th>
          <th>DNI</th>
          <th>Email</th>
          <th>Teléfono</th>
          <th>No-shows</th>
          <th>Bloqueado</th>
          <th>Acciones</th>
        </tr>
      </thead>
      <tbody>
        <tr v-for="p in pacientes" :key="p.id">
          <td>{{ p.id }}</td>
          <td>{{ p.nombreCompleto }}</td>
          <td>{{ p.dni }}</td>
          <td>{{ p.email }}</td>
          <td>{{ p.telefono }}</td>
          <td>{{ p.noShowCount }}</td>
          <td>
            <span v-if="p.bloqueado" style="color: #d32f2f; font-weight: 600">Sí</span>
            <span v-else style="color: #388e3c">No</span>
          </td>
          <td>
            
            <button class="btn-yellow" style="background-color: #ffc107; color: #212529;" @click="abrirFormulario(p)">Actualizar</button>
            <button class="btn-danger" style="margin-left: 8px" @click="eliminar(p.id)">Eliminar</button>
          </td>
        </tr>
      </tbody>
    </table>
    <p v-else>No hay pacientes registrados.</p>
  </div>
</template>

<script>
import Swal from 'sweetalert2'
import { pacientesApi } from '../services/api'

export default {
  name: 'PacientesList',
  data() {
    return {
      pacientes: []
    }
  },
  async mounted() {
    try {
      const res = await pacientesApi.getAll()
      this.pacientes = res.data
    } catch (error) {
      Swal.fire({ 
        icon: 'error',
        title: 'Error',
        text: 'No se pudieron cargar los pacientes.',
        toast: true,
        position: 'top-end',
        showConfirmButton: false
      });
    }
  },
  methods: {
    async abrirFormulario(paciente = null) {
      const isEdit = !!paciente;
      const { value: formValues } = await Swal.fire({
        title: isEdit ? 'Actualizar Paciente' : 'Nuevo Paciente',
        html:
          `<input id="swal-nombre" class="swal2-input" placeholder="Nombre Completo" value="${paciente?.nombreCompleto || ''}">` +
          `<input id="swal-dni" class="swal2-input" placeholder="DNI" value="${paciente?.dni || ''}">` +
          `<input id="swal-email" class="swal2-input" placeholder="Email" value="${paciente?.email || ''}">` +
          `<input id="swal-telefono" class="swal2-input" placeholder="Teléfono" value="${paciente?.telefono || ''}">`,
        focusConfirm: false,
        showCancelButton: true,
        confirmButtonText: isEdit ? 'Guardar' : 'Crear',
        cancelButtonText: 'Cancelar',
        preConfirm: () => {
          const nombre = document.getElementById('swal-nombre').value;
          const dni = document.getElementById('swal-dni').value;
          if (!nombre || !dni) {
            Swal.showValidationMessage('Nombre y DNI son obligatorios');
            return false;
          }
          return {
            nombreCompleto: nombre,
            dni: dni,
            email: document.getElementById('swal-email').value,
            telefono: document.getElementById('swal-telefono').value
          }
        }
      });

      if (formValues) {
        try {
          if (isEdit) {
            const requestBody = {
              ...paciente,
              ...formValues
            };
            const res = await pacientesApi.update(paciente.id, requestBody);
            this.pacientes = this.pacientes.map(p => p.id === paciente.id ? res.data : p);
          } else {
            const requestBody = {
              id: 0,
              ...formValues,
              noShowCount: 0,
              bloqueado: false,
              fechaBloqueo: null,
              createdAt: new Date().toISOString(),
              isActive: true
            };
            const res = await pacientesApi.create(requestBody);
            this.pacientes.push(res.data);
          }

          Swal.fire({
            icon: 'success',
            title: isEdit ? 'Actualizado' : 'Creado',
            toast: true,
            position: 'top-end',
            timer: 3000,
            showConfirmButton: false
          });
        } catch (error) {
          const mensaje = error.response?.data?.mensaje || 'Error al procesar la solicitud.';
          Swal.fire({
            icon: 'error',
            title: 'Error',
            text: mensaje,
            toast: true, position: 'top-end', showConfirmButton: false, timer: 5000
          });
        }
      }
    },
    async eliminar(id) {
      const result = await Swal.fire({
        title: '¿Eliminar paciente?',
        text: "Esta acción es irreversible.",
        icon: 'warning',
        showCancelButton: true,
        confirmButtonColor: '#d32f2f',
        confirmButtonText: 'Eliminar',
        cancelButtonText: 'Cancelar'
      });

      if (result.isConfirmed) {
        try {
          await pacientesApi.delete(id);
          this.pacientes = this.pacientes.filter(p => p.id !== id);
          Swal.fire({
            icon: 'success',
            title: 'Eliminado',
            text: 'El paciente fue removido del sistema.',
            toast: true,
            position: 'top-end',
            timer: 4000,
            showConfirmButton: false
          });
        } catch (error) {
          const mensaje = error.response?.data?.mensaje || 'Error al eliminar el paciente.';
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
