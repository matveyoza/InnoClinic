import type { Appointment } from '../types/appointment';
import { AppointmentStatus } from '../types/enums/appointmentStatus';

export const isPastAppointment = (app: Appointment): boolean => {
  if (!app.date)
    return false;

  const dateOnly = app.date.split('T')[0];
  const rawTime = app.time || '23:59:59';
  const normalizedTime = rawTime.length === 5 ? `${rawTime}:00` : rawTime;

  const appointmentDateTime = new Date(`${dateOnly}T${normalizedTime}`);

  if (Number.isNaN(appointmentDateTime.getTime()))
    return false;

  return appointmentDateTime < new Date();
};

export const isUpcomingStatus = (status: Appointment['status']): boolean =>
  status === AppointmentStatus.Upcoming || String(status).toLowerCase() === 'upcoming' || Number(status) === 0;

export const normalizeAppointments = (appointments: Appointment[]): Appointment[] =>
  appointments.map((app) =>
    isUpcomingStatus(app.status) && isPastAppointment(app) ? { ...app, status: AppointmentStatus.Cancelled } : app
  );