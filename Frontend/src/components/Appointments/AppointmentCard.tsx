import { useState } from "react";
import { z } from "zod";
import { 
    FaMapMarkerAlt, 
    FaCalendarAlt, 
    FaClock, 
    FaFileAlt, 
    FaUser, 
    FaTimes, 
    FaPen,
    FaExternalLinkAlt 
} from "react-icons/fa";
import { AppointmentStatus } from "../../types/enums/appointmentStatus";
import type { Appointment } from "../../types/appointment";
import type { AppointmentDocument } from "../../types/appointmentDocument";
import { useUserStore } from "../../store/useUser";
import guestAvatar from "../../assets/hero.png";

interface AppointmentCardProps {
    appointment: Appointment;
    onDelete?: (appointmentId: string) => Promise<void>;
    onEdit?: (appointment: Appointment) => void;
}

const DEFAULT_STATUS_STYLES: Record<string, string> = {
    upcoming: "bg-emerald-50 text-emerald-700 border-emerald-200",
    completed: "bg-blue-50 text-blue-700 border-blue-200",
    cancelled: "bg-slate-100 text-slate-500 border-slate-200",
};

const appointmentDateTimeSchema = z.object({
    date: z.string().regex(/^\d{4}-\d{2}-\d{2}$/),
    time: z.string().regex(/^\d{2}:\d{2}(?::\d{2})?$/).optional(),
});

const isPastAppointment = (dateStr: string, timeStr: string): boolean => {
    const parsed = appointmentDateTimeSchema.safeParse({
        date: dateStr,
        time: timeStr || undefined,
    });
    if (!parsed.success) {
        return false;
    }

    const timePart = parsed.data.time ?? "23:59:59";
    const appointmentDateTime = new Date(`${parsed.data.date}T${timePart}`);
    if (Number.isNaN(appointmentDateTime.getTime()))
        return false;

    return appointmentDateTime < new Date();
};

const isUpcomingStatus = (status: unknown): boolean => {
    if (status === AppointmentStatus.Upcoming)
        return true;
    const normalized = String(status ?? "").trim().toLowerCase();
    return normalized === "upcoming" || normalized === "0";
};

export const AppointmentCard = ({ appointment, onDelete, onEdit }: AppointmentCardProps) => {
    const user = useUserStore((state) => state.user);
    const [selectedDoc, setSelectedDoc] = useState<AppointmentDocument | null>(null);
    const [isDeleting, setIsDeleting] = useState(false);

    const rawUpcoming = isUpcomingStatus(appointment.status);
    const isPast = rawUpcoming && isPastAppointment(appointment.date, appointment.time);
    const isUpcoming = rawUpcoming && !isPast;

    const effectiveStatus = isPast ? AppointmentStatus.Cancelled : appointment.status;
    const normalizedStatusKey = String(effectiveStatus ?? "").trim().toLowerCase();

    const isDoctor = user?.roles?.includes("Doctor") ?? false;
    const isAdmin = user?.roles?.includes("Admin") ?? false;
    const canDelete = !isDoctor && !isAdmin && Boolean(onDelete);
    const canEdit = !isDoctor && !isAdmin && isUpcoming;

    const statusBadgeStyle = DEFAULT_STATUS_STYLES[normalizedStatusKey] ?? "bg-slate-50 text-slate-700 border-slate-200";

    const displayName = isDoctor ? appointment.patientName : appointment.doctorName;

    const avatarUrl = isDoctor ? appointment.patientAvatarUrl : appointment.doctorAvatarUrl ?? guestAvatar;

    const handleDeleteClick = async () => {
        if (!onDelete || isDeleting)
            return;
        setIsDeleting(true);
        try {
            await onDelete(appointment.id);
        } catch {
            setIsDeleting(false);
        }
    };

    const handleEditClick = () => {
        if (isDeleting)
            return;
        if (onEdit) {
            onEdit(appointment);
            return;
        }
        console.warn("AppointmentCard: onEdit prop was not provided by parent.");
    };

    return (
        <div className="bg-white rounded-xl border border-slate-200 shadow-sm hover:shadow-md transition-all p-5 grid grid-cols-1 md:grid-cols-[1fr_auto_1fr] items-center gap-4">
            <div className="flex items-center gap-4 min-w-0">
                <div className="w-12 h-12 rounded-full bg-emerald-100 text-emerald-700 font-bold flex items-center justify-center text-lg shrink-0 overflow-hidden">
                    {avatarUrl ? (
                        <img
                            src={avatarUrl}
                            alt={displayName}
                            className="w-12 h-12 rounded-full object-cover"
                        />
                    ) : (
                        <FaUser className="w-5 h-5 text-emerald-600" />
                    )}
                </div>
                <div>
                    <h3 className="font-semibold text-slate-800 text-base">{displayName}</h3>

                    {isDoctor && (
                        <p className="text-emerald-600 text-xs font-medium">Patient</p>
                    )}
                    {!isDoctor && !isAdmin && appointment.doctorSpecialty && (
                        <p className="text-emerald-600 text-xs font-medium">{appointment.doctorSpecialty}</p>
                    )}
                    {isAdmin && (
                        <p className="text-slate-500 text-xs font-medium">
                            {appointment.doctorName} • Patient: {appointment.patientName}
                        </p>
                    )}

                    <p className="text-slate-400 text-xs mt-1 flex items-center gap-1.5">
                        <FaMapMarkerAlt className="w-3 h-3 text-slate-400 shrink-0" />
                        <span>{"Room: " + appointment.room}</span>
                    </p>
                </div>
            </div>

            <div className="flex items-center gap-3 bg-slate-50 px-4 py-2.5 rounded-lg border border-slate-100 w-fit md:justify-self-center">
                <div className="flex items-center gap-2">
                    <FaCalendarAlt className="w-3.5 h-3.5 text-emerald-600 shrink-0" />
                    <div className="text-left">
                        <span className="text-[10px] font-semibold text-slate-400 block uppercase leading-none mb-0.5">Date</span>
                        <span className="text-xs font-bold text-slate-800">{appointment.date}</span>
                    </div>
                </div>

                <div className="h-7 w-px bg-slate-200 mx-1" />

                <div className="flex items-center gap-2">
                    <FaClock className="w-3.5 h-3.5 text-emerald-600 shrink-0" />
                    <div className="text-left">
                        <span className="text-[10px] font-semibold text-slate-400 block uppercase leading-none mb-0.5">Time</span>
                        <span className="text-xs font-bold text-emerald-600">{appointment.time}</span>
                    </div>
                </div>
            </div>

            <div className="flex items-center justify-between md:justify-end md:justify-self-end gap-3 w-full md:w-auto">
                <div className="flex flex-col md:items-end gap-2 md:mr-3">
                    <span className={`text-xs px-2.5 py-1 rounded-full border font-semibold w-fit ${statusBadgeStyle}`}>
                        {effectiveStatus}
                    </span>

                    {appointment.documents && appointment.documents.length > 0 && (
                        <div className="flex items-center gap-1.5 mt-1 flex-wrap md:pr-2">
                            <span className="text-xs text-slate-400 mr-1">Docs:</span>
                            {appointment.documents.map((doc) => (
                                <button
                                    key={doc.id}
                                    type="button"
                                    onClick={() => setSelectedDoc(doc)}
                                    className="inline-flex items-center gap-1.5 text-xs font-medium text-emerald-700 bg-emerald-50 hover:bg-emerald-100 border border-emerald-200/60 px-2.5 py-1 rounded-lg cursor-pointer transition-colors"
                                >
                                    <FaFileAlt className="w-3 h-3 text-emerald-600" />
                                    <span>{doc.name}</span>
                                </button>
                            ))}
                        </div>
                    )}
                </div>

                {(canDelete || canEdit) && (
                    <div className="flex flex-col items-center justify-center gap-1 shrink-0 -my-1">
                        {canDelete && (
                            <button
                                type="button"
                                onClick={handleDeleteClick}
                                disabled={isDeleting}
                                title="Delete appointment"
                                aria-label="Delete appointment"
                                className="p-1.5 rounded-lg text-slate-400 hover:text-red-600 hover:bg-red-50 border border-transparent hover:border-red-200 transition-colors cursor-pointer disabled:opacity-50 disabled:cursor-not-allowed"
                            >
                                <FaTimes className="w-4 h-4" />
                            </button>
                        )}

                        {canEdit && (
                            <button
                                type="button"
                                onClick={handleEditClick}
                                disabled={isDeleting}
                                title="Re-book appointment"
                                aria-label="Re-book appointment"
                                className="p-1.5 rounded-lg text-slate-400 hover:text-emerald-600 hover:bg-emerald-50 border border-transparent hover:border-emerald-200 transition-colors cursor-pointer disabled:opacity-50 disabled:cursor-not-allowed"
                            >
                                <FaPen className="w-3.5 h-3.5" />
                            </button>
                        )}
                    </div>
                )}
            </div>

            {selectedDoc && (
                <div className="fixed inset-0 bg-slate-900/40 backdrop-blur-sm z-50 flex items-center justify-center p-4">
                    <div className="bg-white rounded-2xl max-w-md w-full p-6 shadow-xl border border-slate-100 relative">
                        <button
                            type="button"
                            onClick={() => setSelectedDoc(null)}
                            className="absolute top-4 right-4 p-1 text-slate-400 hover:text-slate-600 rounded-lg transition-colors cursor-pointer"
                        >
                            <FaTimes className="w-4 h-4" />
                        </button>

                        <div className="flex items-center gap-3 mb-4">
                            <div className="p-2.5 bg-emerald-50 text-emerald-600 rounded-xl">
                                <FaFileAlt className="w-5 h-5" />
                            </div>
                            <div>
                                <h4 className="text-base font-bold text-slate-800">{selectedDoc.name}</h4>
                                <p className="text-xs text-slate-400">{selectedDoc.type} Document</p>
                            </div>
                        </div>

                        <div className="bg-slate-50 p-8 rounded-xl text-center text-slate-400 text-sm mb-6 border border-slate-200 flex flex-col items-center justify-center gap-2">
                            <FaFileAlt className="w-8 h-8 text-slate-300" />
                            <span>Document preview for <strong className="text-slate-600">{selectedDoc.name}</strong></span>
                        </div>

                        <div className="flex justify-end gap-2">
                            <a
                                href={selectedDoc.fileUrl}
                                target="_blank"
                                rel="noopener noreferrer"
                                className="inline-flex items-center gap-1.5 px-4 py-2 bg-emerald-600 hover:bg-emerald-700 text-white rounded-xl text-sm font-medium transition-colors"
                            >
                                <FaExternalLinkAlt className="w-3.5 h-3.5" />
                                Open File
                            </a>
                        </div>
                    </div>
                </div>
            )}
        </div>
    );
};