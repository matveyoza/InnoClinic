import { useEffect, useMemo, useRef, useState } from "react";
import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import { z } from "zod";
import {
  MdClose,
  MdAttachFile,
  MdDeleteOutline,
  MdDescription,
  MdKeyboardArrowDown,
  MdCheck,
  MdAccessTime,
} from "react-icons/md";
import { AppointmentStatus } from "../../types/enums/appointmentStatus";
import type { Appointment } from "../../types/appointment";
import { useUserStore } from "../../store/useUser";
import { servicesApi } from "../../api/axios";
import type { DoctorDto } from "../../dto/DoctorDto";
import type { BookedTimeSegmentDto } from "../../dto/BookedTimeSegmentDto";
import toast from "react-hot-toast";

const WORK_DAY_START_MINUTES = 8 * 60;  // 08:00
const WORK_DAY_END_MINUTES = 17 * 60;   // 17:00
const DEFAULT_DURATION_MINUTES = 30;

const toMinutes = (timeStr?: string | null): number | null => {
  if (!timeStr || typeof timeStr !== "string") return null;
  const [hours, minutes] = timeStr.split(":").map(Number);
  if (Number.isNaN(hours) || Number.isNaN(minutes)) return null;
  return hours * 60 + minutes;
};

const formatMinutesToTime = (totalMinutes: number): string => {
  const hours = String(Math.floor(totalMinutes / 60)).padStart(2, "0");
  const minutes = String(totalMinutes % 60).padStart(2, "0");
  return `${hours}:${minutes}`;
};

const getTodayDateString = (): string => {
  const now = new Date();
  const year = now.getFullYear();
  const month = String(now.getMonth() + 1).padStart(2, "0");
  const day = String(now.getDate()).padStart(2, "0");
  return `${year}-${month}-${day}`;
};

const appointmentDocumentSchema = z.object({
  id: z.string(),
  name: z.string(),
  type: z.string(),
  fileUrl: z.string(),
});

const createAppointmentSchema = z
  .object({
    doctorId: z.string().min(1, "Please select a doctor"),
    doctorName: z.string().min(1, "Doctor is required"),
    doctorSpecialty: z.string().min(1, "Specialty is required"),
    doctorAvatarUrl: z.string().url("Must be a valid URL").or(z.literal("")).optional(),
    date: z.string().min(1, "Date is required"),
    time: z.string().min(1, "Please choose a time slot"),
    room: z.number().min(1, "Room number must be greater than 0").nullable(),
    status: z.enum([
      AppointmentStatus.Upcoming,
      AppointmentStatus.Completed,
      AppointmentStatus.Cancelled,
    ]),
    documents: z.array(appointmentDocumentSchema),
  })
  .refine(
    (data) => {
      if (!data.date || !data.time) return true;
      const normalized = data.time.length === 5 ? `${data.time}:00` : data.time;
      const selectedDateTime = new Date(`${data.date}T${normalized}`);
      return selectedDateTime > new Date();
    },
    {
      message: "Appointment date and time must be in the future",
      path: ["time"],
    }
  );

type CreateAppointmentInputs = z.infer<typeof createAppointmentSchema>;

interface CreateAppointmentTabProps {
  isOpen: boolean;
  onClose: () => void;
  onSave: (appointment: Omit<Appointment, "id">) => Promise<void>;
  editingAppointment?: Appointment | null;
  onRebook?: (
    oldAppointmentId: string,
    appointment: Omit<Appointment, "id">
  ) => Promise<void>;
}

export const CreateAppointmentTab = ({
  isOpen,
  onClose,
  onSave,
  editingAppointment = null,
  onRebook,
}: CreateAppointmentTabProps) => {
  const user = useUserStore((state) => state.user);
  const fileInputRef = useRef<HTMLInputElement | null>(null);
  const dropdownRef = useRef<HTMLDivElement | null>(null);

  const [doctors, setDoctors] = useState<DoctorDto[]>([]);
  const [isLoadingDoctors, setIsLoadingDoctors] = useState(false);
  const [isDropdownOpen, setIsDropdownOpen] = useState(false);

  const [isTimeModalOpen, setIsTimeModalOpen] = useState(false);
  const [bookedSegments, setBookedSegments] = useState<BookedTimeSegmentDto[]>([]);
  const [isLoadingSlots, setIsLoadingSlots] = useState(false);

  const isRebookMode = Boolean(editingAppointment);

  const {
    register,
    handleSubmit,
    reset,
    watch,
    setValue,
    formState: { errors, isSubmitting },
  } = useForm<CreateAppointmentInputs>({
    resolver: zodResolver(createAppointmentSchema),
    defaultValues: {
      doctorId: "",
      doctorName: "",
      doctorSpecialty: "",
      doctorAvatarUrl: "",
      date: "",
      time: "",
      room: null,
      status: AppointmentStatus.Upcoming,
      documents: [],
    },
  });

  useEffect(() => {
    if (!isOpen) return;

    if (editingAppointment) {
      const normalizedTime = editingAppointment.time
        ? editingAppointment.time.slice(0, 5)
        : "";

      reset({
        doctorId: editingAppointment.doctorId,
        doctorName: editingAppointment.doctorName,
        doctorSpecialty: editingAppointment.doctorSpecialty ?? "",
        doctorAvatarUrl: editingAppointment.doctorAvatarUrl ?? "",
        date: editingAppointment.date,
        time: normalizedTime,
        room: editingAppointment.room ? Number(editingAppointment.room) : null,
        status: AppointmentStatus.Upcoming,
        documents: editingAppointment.documents ?? [],
      });
    } else {
      reset({
        doctorId: "",
        doctorName: "",
        doctorSpecialty: "",
        doctorAvatarUrl: "",
        date: "",
        time: "",
        room: null,
        status: AppointmentStatus.Upcoming,
        documents: [],
      });
    }
  }, [isOpen, editingAppointment, reset]);

  const documents = watch("documents");
  const selectedDoctorId = watch("doctorId");
  const selectedDoctorName = watch("doctorName");
  const selectedDate = watch("date");
  const selectedTime = watch("time");
  const roomValue = watch("room");

  const todayStr = getTodayDateString();

  const selectedDoctor = useMemo(
    () => doctors.find((doc) => doc.id === selectedDoctorId),
    [doctors, selectedDoctorId]
  );

  const appointmentDuration =
    selectedDoctor?.appointmentDuration && selectedDoctor.appointmentDuration > 0
      ? selectedDoctor.appointmentDuration
      : DEFAULT_DURATION_MINUTES;

  useEffect(() => {
    if (!isOpen) return;

    const fetchDoctors = async () => {
      setIsLoadingDoctors(true);
      try {
        const response = await servicesApi.get<DoctorDto[]>("/doctor-profiles");
        setDoctors(response.data);
      } catch (error) {
        console.error("Failed to fetch doctors:", error);
        toast.error("Failed to load doctors. Please check your connection.");
      } finally {
        setIsLoadingDoctors(false);
      }
    };

    fetchDoctors();
  }, [isOpen]);

  useEffect(() => {
    const handleClickOutside = (event: MouseEvent) => {
      if (dropdownRef.current && !dropdownRef.current.contains(event.target as Node)) {
        setIsDropdownOpen(false);
      }
    };
    document.addEventListener("mousedown", handleClickOutside);
    return () => document.removeEventListener("mousedown", handleClickOutside);
  }, []);

  const timeSlots = useMemo(() => {
    const slots: { start: string; end: string; isUnavailable: boolean }[] = [];
    const segments = Array.isArray(bookedSegments) ? bookedSegments : [];

    const currentToday = getTodayDateString();
    const now = new Date();
    const currentMinutes = now.getHours() * 60 + now.getMinutes();

    for (
      let startMin = WORK_DAY_START_MINUTES;
      startMin + appointmentDuration <= WORK_DAY_END_MINUTES;
      startMin += appointmentDuration
    ) {
      const endMin = startMin + appointmentDuration;

      const isBooked = segments.some((seg) => {
        const bookedStart = toMinutes(seg.startTime);
        if (bookedStart === null) return false;
        const bookedEnd = bookedStart + appointmentDuration;
        return bookedStart < endMin && startMin < bookedEnd;
      });

      const isPast =
        Boolean(selectedDate) &&
        (selectedDate < currentToday ||
          (selectedDate === currentToday && startMin <= currentMinutes));

      slots.push({
        start: formatMinutesToTime(startMin),
        end: formatMinutesToTime(endMin),
        isUnavailable: isBooked || isPast,
      });
    }

    return slots;
  }, [appointmentDuration, bookedSegments, selectedDate]);

  if (!isOpen) return null;

  const formatDoctorName = (doc: DoctorDto) => {
    const fullName = [doc.firstName, doc.lastName].filter(Boolean).join(" ").trim();
    if (fullName) return `Dr. ${fullName}`;
    return doc.userName || doc.email || "";
  };

  const handleSelectDoctor = (doc: DoctorDto) => {
    const formattedName = formatDoctorName(doc);

    setValue("doctorId", doc.id, { shouldValidate: true });
    setValue("doctorName", formattedName, { shouldValidate: true });
    setValue("doctorSpecialty", doc.specialty ?? "", { shouldValidate: true });
    setValue("room", doc.roomNumber ?? null, { shouldValidate: true });
    setValue("doctorAvatarUrl", doc.avatarUrl || "", { shouldValidate: true });
    setValue("time", "");

    setIsDropdownOpen(false);
  };

  const dateRegistration = register("date", {
    onChange: () => {
      setValue("time", "");
    },
  });

  const handleOpenTimeModal = async () => {
    if (!selectedDoctorId || !selectedDate) {
      toast.error("Please select a doctor and date first.");
      return;
    }

    if (selectedDate < getTodayDateString()) {
      toast.error("Please choose today or a future date.");
      return;
    }

    setIsTimeModalOpen(true);
    setIsLoadingSlots(true);

    try {
      const response = await servicesApi.get<BookedTimeSegmentDto[]>(
        `/time-segments/${selectedDoctorId}`,
        { params: { date: selectedDate } }
      );
      setBookedSegments(Array.isArray(response.data) ? response.data : []);
    } catch (error) {
      console.error("Failed to fetch booked segments:", error);
      toast.error("Failed to load booked time slots.");
      setBookedSegments([]);
    } finally {
      setIsLoadingSlots(false);
    }
  };

  const handleSelectTimeSlot = (slotStart: string) => {
    setValue("time", slotStart, { shouldValidate: true });
    setIsTimeModalOpen(false);
  };

  const handleFileUpload = (files: FileList | null) => {
    if (!files || files.length === 0) return;

    const newDocs = Array.from(files).map((file) => ({
      id: crypto.randomUUID(),
      name: file.name,
      type: file.type || "application/octet-stream",
      fileUrl: URL.createObjectURL(file),
    }));

    setValue("documents", [...documents, ...newDocs]);
    if (fileInputRef.current) fileInputRef.current.value = "";
  };

  const handleRemoveDoc = (id: string) => {
    setValue(
      "documents",
      documents.filter((doc) => doc.id !== id)
    );
  };

  const submitAppointment = async (data: CreateAppointmentInputs) => {
    if (!user?.id) {
      toast.error("User session not found. Please log in again.");
      return;
    }

    const payload: Omit<Appointment, "id"> = {
      patientId: editingAppointment?.patientId || user.id,
      patientName: editingAppointment?.patientName || user.userName,
      patientAvatarUrl:
        editingAppointment?.patientAvatarUrl ?? user?.avatarUrl ?? null,
      doctorId: data.doctorId,
      doctorName: data.doctorName,
      doctorSpecialty: data.doctorSpecialty,
      doctorAvatarUrl: data.doctorAvatarUrl || null,
      date: data.date,
      time: data.time,
      room: data.room,
      status: data.status,
      documents: data.documents.length > 0 ? data.documents : undefined,
    };

    try {
      if (editingAppointment && onRebook) {
        const oldTime = editingAppointment.time?.slice(0, 5) ?? "";
        if (
          editingAppointment.doctorId === data.doctorId &&
          editingAppointment.date === data.date &&
          oldTime === data.time
        ) {
          toast.error("Please select a new doctor, date, or time slot to re-book.");
          return;
        }

        await onRebook(editingAppointment.id, payload);
      } else {
        await onSave(payload);
      }

      reset();
      onClose();
    } catch (error: any) {
      const isConflict =
        error?.response?.status === 409 ||
        error?.code === "FAILED_PRECONDITION" ||
        error?.code === "ALREADY_EXISTS";

      if (isConflict) {
        toast.error("This time slot was just booked. Please choose another time.");
        setValue("time", "");
      } else {
        const message =
          error?.response?.data?.message ||
          error?.message ||
          "Failed to save appointment.";
        toast.error(message);
      }
    }
  };

  const handleModalClose = () => {
    setIsDropdownOpen(false);
    setIsTimeModalOpen(false);
    reset();
    onClose();
  };

  const canChooseTime = Boolean(selectedDoctorId && selectedDate);

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center p-4">
      <div
        className="fixed inset-0 bg-slate-900/40 backdrop-blur-xs transition-opacity"
        onClick={handleModalClose}
      />

      <aside className="relative w-full max-w-lg max-h-[90vh] bg-white rounded-2xl shadow-2xl flex flex-col z-10 overflow-hidden">
        <div className="flex items-center justify-between px-6 py-5 border-b border-slate-100">
          <div>
            <h2 className="text-xl font-bold text-slate-800">
              {isRebookMode ? "Re-book Appointment" : "New Appointment"}
            </h2>
            <p className="text-xs text-slate-400 mt-0.5">
              {isRebookMode
                ? "Select a different doctor, date, or time slot"
                : "Fill in appointment and clinical details"}
            </p>
          </div>
          <button
            type="button"
            onClick={handleModalClose}
            className="p-2 text-slate-400 hover:text-slate-600 rounded-lg hover:bg-slate-100 transition-colors cursor-pointer"
          >
            <MdClose className="w-5 h-5" />
          </button>
        </div>

        <form
          onSubmit={handleSubmit(submitAppointment)}
          className="flex-1 overflow-y-auto p-6 space-y-4"
        >
          <div className="relative" ref={dropdownRef}>
            <label className="block text-xs font-semibold text-slate-600 uppercase mb-1">
              Doctor
            </label>
            <button
              type="button"
              onClick={() => setIsDropdownOpen((prev) => !prev)}
              className={`w-full px-3.5 py-2 text-sm border rounded-lg flex items-center justify-between bg-white text-left transition-all cursor-pointer ${
                errors.doctorId || errors.doctorName
                  ? "border-red-500 focus:ring-red-500/20"
                  : isDropdownOpen
                    ? "border-emerald-600 ring-2 ring-emerald-500/20"
                    : "border-slate-200 hover:border-slate-300"
              }`}
            >
              <span
                className={
                  selectedDoctorName ? "text-slate-800 font-medium" : "text-slate-400"
                }
              >
                {isLoadingDoctors
                  ? "Loading doctors..."
                  : selectedDoctorName || "Select a doctor"}
              </span>
              <MdKeyboardArrowDown
                className={`w-5 h-5 text-slate-400 transition-transform duration-150 ${
                  isDropdownOpen ? "rotate-180" : ""
                }`}
              />
            </button>

            {isDropdownOpen && (
              <ul
                role="listbox"
                className="absolute z-30 mt-1.5 w-full max-h-48 overflow-y-auto bg-white border border-slate-200 rounded-xl shadow-lg divide-y divide-slate-100"
              >
                {isLoadingDoctors ? (
                  <li className="px-4 py-3 text-xs text-slate-400 text-center">
                    Loading doctors...
                  </li>
                ) : doctors.length === 0 ? (
                  <li className="px-4 py-3 text-xs text-slate-400 text-center">
                    No doctors available
                  </li>
                ) : (
                  doctors.map((doc) => {
                    const isSelected = doc.id === selectedDoctorId;
                    return (
                      <li
                        key={doc.id}
                        role="option"
                        aria-selected={isSelected}
                        onClick={() => handleSelectDoctor(doc)}
                        className={`px-3.5 py-2.5 flex items-center justify-between cursor-pointer transition-colors ${
                          isSelected
                            ? "bg-emerald-50/80 text-emerald-900"
                            : "hover:bg-slate-50 text-slate-700"
                        }`}
                      >
                        <div className="min-w-0 pr-2">
                          <p className="text-sm font-medium truncate">
                            {formatDoctorName(doc)}
                          </p>
                          <p className="text-xs text-slate-400 truncate">
                            {doc.specialty} • Room {doc.roomNumber}
                            {doc.appointmentDuration ? ` • ${doc.appointmentDuration} min` : ""}
                          </p>
                        </div>
                        {isSelected && (
                          <MdCheck className="w-4 h-4 text-emerald-600 shrink-0" />
                        )}
                      </li>
                    );
                  })
                )}
              </ul>
            )}

            {(errors.doctorId || errors.doctorName) && (
              <p className="text-red-500 text-xs font-medium mt-1">
                {errors.doctorId?.message || errors.doctorName?.message}
              </p>
            )}
          </div>

          <div className="grid grid-cols-2 gap-4">
            <div>
              <label className="block text-xs font-semibold text-slate-600 uppercase mb-1">
                Specialty
              </label>
              <input
                readOnly
                tabIndex={-1}
                placeholder="Auto-filled"
                className="w-full px-3.5 py-2 text-sm border border-slate-200 rounded-lg bg-slate-50 text-slate-500 cursor-not-allowed pointer-events-none select-none focus:outline-none"
                {...register("doctorSpecialty")}
              />
              {errors.doctorSpecialty && (
                <p className="text-red-500 text-xs font-medium mt-1">
                  {errors.doctorSpecialty.message}
                </p>
              )}
            </div>

            <div>
              <label className="block text-xs font-semibold text-slate-600 uppercase mb-1">
                Room Number
              </label>
              <input
                readOnly
                tabIndex={-1}
                type="text"
                value={roomValue && roomValue > 0 ? roomValue : ""}
                placeholder="Auto-filled"
                className="w-full px-3.5 py-2 text-sm border border-slate-200 rounded-lg bg-slate-50 text-slate-500 cursor-not-allowed pointer-events-none select-none focus:outline-none"
              />
              {errors.room && (
                <p className="text-red-500 text-xs font-medium mt-1">
                  {errors.room.message}
                </p>
              )}
            </div>
          </div>

          <div className="grid grid-cols-2 gap-4">
            <div>
              <label className="block text-xs font-semibold text-slate-600 uppercase mb-1">
                Date
              </label>
              <input
                type="date"
                min={todayStr}
                className={`w-full px-3.5 py-2 text-sm border rounded-lg transition-all ${
                  errors.date
                    ? "border-red-500 focus:ring-red-500/20 focus:border-red-500"
                    : "border-slate-200 focus:outline-none focus:ring-2 focus:ring-emerald-500/20 focus:border-emerald-600"
                }`}
                {...dateRegistration}
              />
              {errors.date && (
                <p className="text-red-500 text-xs font-medium mt-1">
                  {errors.date.message}
                </p>
              )}
            </div>

            <div>
              <label className="block text-xs font-semibold text-slate-600 uppercase mb-1">
                Time
              </label>
              <button
                type="button"
                disabled={!canChooseTime}
                onClick={handleOpenTimeModal}
                className={`w-full px-3.5 py-2 text-sm border rounded-lg flex items-center justify-between transition-all ${
                  !canChooseTime
                    ? "bg-slate-50 border-slate-200 text-slate-400 cursor-not-allowed"
                    : errors.time
                      ? "bg-white border-red-500 text-slate-700 cursor-pointer"
                      : selectedTime
                        ? "bg-white border-emerald-600 text-slate-800 font-medium cursor-pointer"
                        : "bg-white border-slate-200 hover:border-emerald-500 text-slate-600 cursor-pointer"
                }`}
              >
                <span>
                  {selectedTime
                    ? selectedTime
                    : canChooseTime
                      ? "Choose the time"
                      : "Select doctor & date"}
                </span>
                <MdAccessTime className="w-4 h-4 text-slate-400 shrink-0" />
              </button>
              {errors.time && (
                <p className="text-red-500 text-xs font-medium mt-1">
                  {errors.time.message}
                </p>
              )}
            </div>
          </div>

          <div className="pt-2 border-t border-slate-100">
            <div className="flex items-center justify-between mb-2">
              <label className="text-xs font-semibold text-slate-600 uppercase">
                Clinical Documents
              </label>
              <button
                type="button"
                onClick={() => fileInputRef.current?.click()}
                className="inline-flex items-center gap-1.5 text-xs font-semibold text-emerald-600 hover:text-emerald-700 bg-emerald-50 hover:bg-emerald-100/70 px-2.5 py-1.5 rounded-md transition-colors cursor-pointer"
              >
                <MdAttachFile className="w-4 h-4" />
                Attach Doc
              </button>
              <input
                ref={fileInputRef}
                type="file"
                multiple
                className="hidden"
                accept=".pdf,.doc,.docx,.png,.jpg,.jpeg,.xml"
                onChange={(e) => handleFileUpload(e.target.files)}
              />
            </div>

            {documents.length > 0 ? (
              <ul className="space-y-2 mt-2">
                {documents.map((doc) => (
                  <li
                    key={doc.id}
                    className="flex items-center justify-between p-2.5 bg-slate-50 border border-slate-200 rounded-lg text-xs text-slate-700"
                  >
                    <div className="flex items-center gap-2 truncate">
                      <MdDescription className="w-4 h-4 text-emerald-600 shrink-0" />
                      <span className="truncate font-medium">{doc.name}</span>
                    </div>
                    <button
                      type="button"
                      onClick={() => handleRemoveDoc(doc.id)}
                      className="text-slate-400 hover:text-rose-500 p-1 transition-colors cursor-pointer"
                    >
                      <MdDeleteOutline className="w-4 h-4" />
                    </button>
                  </li>
                ))}
              </ul>
            ) : (
              <p className="text-xs text-slate-400 italic">No files attached yet.</p>
            )}
          </div>

          <div className="pt-4 border-t border-slate-100 flex items-center justify-end gap-3">
            <button
              type="button"
              onClick={handleModalClose}
              className="px-4 py-2 text-sm font-semibold text-slate-600 hover:bg-slate-100 rounded-lg transition-colors cursor-pointer"
            >
              Cancel
            </button>
            <button
              type="submit"
              disabled={isSubmitting}
              className="px-5 py-2 text-sm font-semibold text-white bg-emerald-600 hover:bg-emerald-700 disabled:opacity-60 rounded-lg shadow-sm transition-colors cursor-pointer"
            >
              {isSubmitting
                ? "Saving..."
                : isRebookMode
                  ? "Re-book Appointment"
                  : "Save Appointment"}
            </button>
          </div>
        </form>

        {isTimeModalOpen && (
          <div
            className="absolute inset-0 z-40 flex items-center justify-center p-5 bg-slate-900/35 backdrop-blur-[1px]"
            onClick={() => setIsTimeModalOpen(false)}
          >
            <div
              className="w-full max-w-md bg-white rounded-xl shadow-xl border border-slate-200 overflow-hidden flex flex-col max-h-[80%]"
              onClick={(e) => e.stopPropagation()}
            >
              <div className="flex items-center justify-between px-4 py-3 border-b border-slate-100">
                <div>
                  <h3 className="text-sm font-bold text-slate-800">
                    Choose Appointment Time
                  </h3>
                  <p className="text-xs text-slate-400">
                    {selectedDate} • 08:00–17:00 ({appointmentDuration} min segments)
                  </p>
                </div>
                <button
                  type="button"
                  onClick={() => setIsTimeModalOpen(false)}
                  className="p-1.5 text-slate-400 hover:text-slate-600 rounded-lg hover:bg-slate-100 cursor-pointer"
                >
                  <MdClose className="w-4 h-4" />
                </button>
              </div>

              <div className="p-4 overflow-y-auto">
                {isLoadingSlots ? (
                  <p className="text-xs text-slate-400 text-center py-8">
                    Loading doctor's schedule...
                  </p>
                ) : (
                  <div className="grid grid-cols-3 gap-2.5">
                    {timeSlots.map((slot) => {
                      const isChosen = selectedTime === slot.start;
                      return (
                        <button
                          key={slot.start}
                          type="button"
                          disabled={slot.isUnavailable}
                          onClick={() => handleSelectTimeSlot(slot.start)}
                          className={`py-2 px-2.5 rounded-lg text-xs font-semibold border transition-all ${
                            slot.isUnavailable
                              ? "bg-slate-200 text-slate-400 border-slate-200 cursor-not-allowed"
                              : isChosen
                                ? "bg-emerald-50 text-emerald-700 border-emerald-600 ring-2 ring-emerald-500/20 cursor-pointer"
                                : "bg-white text-slate-700 border-slate-200 hover:border-emerald-500 hover:text-emerald-700 cursor-pointer"
                          }`}
                        >
                          {slot.start} - {slot.end}
                        </button>
                      );
                    })}
                  </div>
                )}
              </div>
            </div>
          </div>
        )}
      </aside>
    </div>
  );
};