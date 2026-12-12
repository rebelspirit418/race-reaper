class_name CarPhysics
extends RefCounted
## Real-time car dynamics for the player car: a bicycle model with Pacejka-style
## tyres, load transfer between the axles, a power-limited engine with an
## automatic 6-speed box, aerodynamic drag and rolling resistance.
## Drifting is not scripted: the handbrake and power oversteer take grip away
## from the rear tyres and the car slides because the forces say so.
##
## State lives in the vehicle dictionary:
##   vel: Vector2 (world x/z, m/s), yaw_rate: float (rad/s), gear: int, rpm: float,
##   slip: float (0..1 rear slide amount, for smoke / sound / drift score)
## and `speed` is kept as the forward speed so the rest of the game keeps working.

const G := 9.81
const MASS := 1320.0
const INERTIA := 2100.0        # yaw inertia, kg m^2
const CG_FRONT := 1.22         # CG to front axle, m
const CG_REAR := 1.38          # CG to rear axle, m
const CG_HEIGHT := 0.52
const MU_WET := 0.92           # tyre grip on wet asphalt (the city is always wet)
const TYRE_B := 9.0            # Pacejka stiffness
const TYRE_C := 1.45           # Pacejka shape
const DRAG_K := 0.40           # 0.5 * rho * Cd * A
const ROLL_K := 11.0           # rolling resistance, N per m/s
const BRAKE_FORCE := 11500.0
const MAX_STEER := 0.62        # rad at parking speed
const IDLE_RPM := 900.0
const REDLINE_RPM := 7800.0
const GEAR_TOPS := [0.22, 0.38, 0.55, 0.72, 0.87, 1.0]   # top of each gear as a fraction of vmax

const SUBSTEPS := 4


static func init_state(v: Dictionary) -> void:
	# A car that has not been simulated for a while (parked, just entered) restarts
	# from its stored speed and heading instead of an old velocity.
	var now := Time.get_ticks_msec()
	if v.has("vel") and now - int(v.get("phys_t", 0)) > 300:
		v.erase("vel")
	v.phys_t = now
	if not v.has("vel"):
		var f := Vector2(sin(v.yaw), cos(v.yaw))
		v.vel = f * float(v.get("speed", 0.0))
		v.yaw_rate = 0.0
		v.gear = 1
		v.rpm = IDLE_RPM
		v.slip = 0.0
		v.ax_local = 0.0


## throttle: -1..1 (negative = brake, then reverse), steer: -1..1 (positive = left),
## handbrake: locks the rear, boost: power multiplier (nitro).
static func step(v: Dictionary, throttle: float, steer: float, handbrake: bool, boost: float, dt: float) -> void:
	init_state(v)
	var vmax: float = maxf(float(v.max_speed), 5.0)
	# Engine power chosen so the car tops out exactly at its catalogue top speed.
	var power := (DRAG_K * vmax * vmax * vmax + ROLL_K * vmax * vmax) * boost
	var h := dt / float(SUBSTEPS)
	for i in SUBSTEPS:
		_substep(v, throttle, steer, handbrake, power, vmax, h)
	var fwd := Vector2(sin(v.yaw), cos(v.yaw))
	v.speed = v.vel.dot(fwd)
	_gearbox(v, vmax)


static func _substep(v: Dictionary, throttle: float, steer: float, handbrake: bool, power: float, vmax: float, h: float) -> void:
	var fwd := Vector2(sin(v.yaw), cos(v.yaw))
	var right := Vector2(cos(v.yaw), -sin(v.yaw))
	var vx: float = v.vel.dot(fwd)          # forward
	var vy: float = v.vel.dot(right)        # sideways (to the right)
	var w: float = v.yaw_rate
	var speed := absf(vx)
	var total := Vector2(vx, vy).length()
	var wheelbase := CG_FRONT + CG_REAR

	# Steering gets quicker at parking speed and calmer at 200 km/h, like a real rack.
	var steer_angle := steer * MAX_STEER / (1.0 + speed * 0.055)

	# --- longitudinal forces ---
	var drive := 0.0
	var brake := 0.0
	if throttle > 0.0:
		if vx < -0.5:
			brake = throttle * BRAKE_FORCE
		else:
			drive = throttle * minf(MASS * 6.5, power / maxf(speed, 3.0))
	elif throttle < 0.0:
		if vx > 0.5:
			brake = -throttle * BRAKE_FORCE
		else:
			drive = throttle * MASS * 3.2           # reverse
	if handbrake and speed > 0.5:
		brake += BRAKE_FORCE * 0.35
	var fx := drive - signf(vx) * brake - DRAG_K * vx * absf(vx) - ROLL_K * vx
	if total < 0.6 and drive == 0.0:
		fx = -vx * MASS / h * 0.5                  # come to a clean stop

	# --- axle loads with longitudinal weight transfer ---
	var transfer := CG_HEIGHT / wheelbase * MASS * float(v.ax_local)
	var load_f := maxf(MASS * G * CG_REAR / wheelbase - transfer, MASS * G * 0.15)
	var load_r := maxf(MASS * G * CG_FRONT / wheelbase + transfer, MASS * G * 0.15)

	# --- lateral tyre forces ---
	var fy_f := 0.0
	var fy_r := 0.0
	if total > 1.0:
		var ref := maxf(speed, 0.5)
		var alpha_f := atan2(vy + w * CG_FRONT, ref) - steer_angle * signf(vx)
		var alpha_r := atan2(vy - w * CG_REAR, ref)
		var mu_r := MU_WET * (0.42 if handbrake else 1.0)
		# Rear tyres share grip between driving and cornering (power oversteer).
		var long_use := clampf(absf(drive) / (MU_WET * load_r), 0.0, 0.95)
		var lat_cap_r := mu_r * load_r * sqrt(1.0 - long_use * long_use)
		fy_f = -MU_WET * load_f * sin(TYRE_C * atan(TYRE_B * alpha_f))
		fy_r = -lat_cap_r * sin(TYRE_C * atan(TYRE_B * alpha_r))
		v.slip = clampf(absf(alpha_r) / 0.35, 0.0, 1.0)
	else:
		v.slip = 0.0

	# --- integrate in the car's frame ---
	var ax := (fx - fy_f * sin(steer_angle)) / MASS + vy * w
	var ay := (fy_r + fy_f * cos(steer_angle)) / MASS - vx * w
	var w_dot := (CG_FRONT * fy_f * cos(steer_angle) - CG_REAR * fy_r) / INERTIA
	vx += ax * h
	vy += ay * h
	w += w_dot * h
	if total < 2.0:
		# Too slow for slip angles to mean anything: roll like a kinematic car.
		var k := clampf((2.0 - total) / 2.0, 0.0, 1.0)
		w = lerpf(w, vx * tan(steer_angle) / wheelbase, k)
		vy = lerpf(vy, 0.0, k)
	vx = clampf(vx, -vmax * 0.45, vmax * 1.15)
	v.ax_local = ax
	v.yaw_rate = w
	v.yaw += w * h
	var nf := Vector2(sin(v.yaw), cos(v.yaw))
	var nr := Vector2(cos(v.yaw), -sin(v.yaw))
	v.vel = nf * vx + nr * vy


static func _gearbox(v: Dictionary, vmax: float) -> void:
	var frac := absf(float(v.speed)) / vmax
	var gear := 1
	for i in GEAR_TOPS.size():
		if frac > float(GEAR_TOPS[i]) * 0.97:
			gear = i + 2
	gear = mini(gear, GEAR_TOPS.size())
	var lo: float = 0.0 if gear == 1 else float(GEAR_TOPS[gear - 2]) * 0.6
	var hi: float = float(GEAR_TOPS[gear - 1])
	var t := clampf((frac - lo) / maxf(hi - lo, 0.01), 0.0, 1.0)
	v.gear = gear if float(v.speed) >= -0.5 else -1
	v.rpm = lerpf(IDLE_RPM + 1600.0, REDLINE_RPM, t) if frac > 0.01 else IDLE_RPM


## Bounce off a wall along one world axis (0 = x, 1 = z), losing most of the energy.
static func hit_wall(v: Dictionary, axis: int) -> void:
	init_state(v)
	var vel: Vector2 = v.vel
	if axis == 0:
		vel.x *= -0.3
	else:
		vel.y *= -0.3
	v.vel = vel * 0.8
	v.yaw_rate *= 0.5
