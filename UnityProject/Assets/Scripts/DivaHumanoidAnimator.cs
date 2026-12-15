using UnityEngine;

/// <summary>
/// Lightweight procedural humanoid locomotion for the mobile avatar.
/// Uses a small number of transforms rather than a full Animator Controller.
/// </summary>
public sealed class DivaHumanoidAnimator : MonoBehaviour
{
    Transform torso, hips, leftArm, rightArm, leftLeg, rightLeg;
    Quaternion torsoRest, hipsRest, leftArmRest, rightArmRest, leftLegRest, rightLegRest;
    bool moving, running, riding, tucked, wheelie, victoryDance;
    float gait,victoryDanceEndsAt;

    public void Configure(Transform torsoPivot, Transform hipsPivot, Transform armL, Transform armR, Transform legL, Transform legR)
    {
        torso = torsoPivot; hips = hipsPivot; leftArm = armL; rightArm = armR; leftLeg = legL; rightLeg = legR;
        if (torso != null) torsoRest = torso.localRotation;
        if (hips != null) hipsRest = hips.localRotation;
        if (leftArm != null) leftArmRest = leftArm.localRotation;
        if (rightArm != null) rightArmRest = rightArm.localRotation;
        if (leftLeg != null) leftLegRest = leftLeg.localRotation;
        if (rightLeg != null) rightLegRest = rightLeg.localRotation;
    }

    public void SetMotion(bool isMoving, bool isRunning, bool isRiding)
    {
        moving = isMoving;
        running = isRunning;
        riding = isRiding;
    }
    public void SetVehicleTrick(bool isTucked,bool isWheelie){tucked=isTucked;wheelie=isWheelie;}
    public void PlayVictoryDance(){
        moving=false;running=false;riding=false;tucked=false;wheelie=false;
        victoryDance=true;victoryDanceEndsAt=Time.time+4.2f;
    }

    void Update()
    {
        if(victoryDance){
            float rhythm=Time.time*8.5f;
            float wave=Mathf.Sin(rhythm);
            if(leftArm!=null)leftArm.localRotation=Quaternion.Slerp(leftArm.localRotation,leftArmRest*Quaternion.Euler(-35f+wave*18f,0f,-48f),Time.deltaTime*10f);
            if(rightArm!=null)rightArm.localRotation=Quaternion.Slerp(rightArm.localRotation,rightArmRest*Quaternion.Euler(-35f-wave*18f,0f,48f),Time.deltaTime*10f);
            if(torso!=null)torso.localRotation=Quaternion.Slerp(torso.localRotation,torsoRest*Quaternion.Euler(0f,wave*18f,Mathf.Cos(rhythm)*8f),Time.deltaTime*9f);
            if(hips!=null)hips.localRotation=Quaternion.Slerp(hips.localRotation,hipsRest*Quaternion.Euler(0f,-wave*12f,Mathf.Sin(rhythm*.5f)*6f),Time.deltaTime*9f);
            if(Time.time>=victoryDanceEndsAt)victoryDance=false;
            return;
        }
        float speed = moving ? (running ? 13.5f : 9.5f) : 2.2f;
        gait += Time.deltaTime * speed;
        float stride = moving && !riding ? Mathf.Sin(gait) * (running ? 39f : 27f) : 0f;
        float idle = Mathf.Sin(Time.time * 2.1f);
        float rideArm = riding ? -24f : 0f;

        if (leftLeg != null)
            leftLeg.localRotation = Quaternion.Slerp(leftLeg.localRotation, leftLegRest * Quaternion.Euler(stride, 0f, 0f), Time.deltaTime * 13f);
        if (rightLeg != null)
            rightLeg.localRotation = Quaternion.Slerp(rightLeg.localRotation, rightLegRest * Quaternion.Euler(-stride, 0f, 0f), Time.deltaTime * 13f);
        if (leftArm != null)
            leftArm.localRotation = Quaternion.Slerp(leftArm.localRotation, leftArmRest * Quaternion.Euler(-stride * .72f + rideArm, 0f, riding ? -9f : 0f), Time.deltaTime * 12f);
        if (rightArm != null)
            rightArm.localRotation = Quaternion.Slerp(rightArm.localRotation, rightArmRest * Quaternion.Euler(stride * .72f + rideArm, 0f, riding ? 9f : 0f), Time.deltaTime * 12f);
        if (torso != null)
        {
            float lean = riding ? (tucked ? 48f : wheelie ? -15f : 12f) : (moving ? (running ? 7f : 3f) : 0f);
            torso.localRotation = Quaternion.Slerp(torso.localRotation, torsoRest * Quaternion.Euler(lean + idle * (moving ? 1.2f : 1.8f), 0f, moving ? Mathf.Sin(gait) * 2.2f : idle * 1.2f), Time.deltaTime * 7f);
            Vector3 p = torso.localPosition;
            p.y = 1.05f + (moving ? Mathf.Abs(Mathf.Sin(gait * 2f)) * (running ? .045f : .025f) : Mathf.Sin(Time.time * 2.1f) * .012f);
            torso.localPosition = p;
        }
        if (hips != null)
            hips.localRotation = Quaternion.Slerp(hips.localRotation, hipsRest * Quaternion.Euler(riding ? (tucked ? -22f : wheelie ? 8f : -7f) : 0f, 0f, moving ? Mathf.Sin(gait) * 1.4f : 0f), Time.deltaTime * 7f);
    }
}
